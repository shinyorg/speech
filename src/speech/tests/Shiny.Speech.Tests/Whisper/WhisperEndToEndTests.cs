using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Shiny.Speech.Whisper;
using Whisper.net.Ggml;

namespace Shiny.Speech.Tests.Whisper;

/// <summary>
/// Real download + native load + transcription. Skipped unless <c>SHINY_WHISPER_E2E=1</c>: it downloads
/// the Tiny model (78 MB) into the default cache once. Audio comes from <c>SHINY_WHISPER_SAMPLE</c> (a WAV
/// file) or, on macOS, is generated with <c>say</c> at 22.05 kHz so the resampler is exercised too.
/// </summary>
public class WhisperEndToEndTests
{
    const string Sentence = "Remember to buy milk and eggs on the way home.";

    static bool Enabled => Environment.GetEnvironmentVariable("SHINY_WHISPER_E2E") == "1";

    [Test]
    public async Task DownloadTinyAndTranscribe()
    {
        Skip.Unless(Enabled, "Set SHINY_WHISPER_E2E=1 to download Tiny and run a real transcription.");

        var sample = Environment.GetEnvironmentVariable("SHINY_WHISPER_SAMPLE") ?? GenerateSample();
        Skip.When(sample == null, "No sample: set SHINY_WHISPER_SAMPLE to a WAV file (or run on macOS, where `say` generates one).");

        var services = new ServiceCollection()
            .AddLogging()
            .AddWhisperTranscriber(new WhisperConfig { ModelType = GgmlType.Tiny, UseGpu = Environment.GetEnvironmentVariable("SHINY_WHISPER_E2E_CPU") != "1" })
            .BuildServiceProvider();

        var store = services.GetRequiredService<IWhisperModelStore>();
        var model = WhisperModels.Find(GgmlType.Tiny)!;

        var progress = new ListProgress<WhisperDownloadProgress>();
        var download = Stopwatch.StartNew();
        await store.DownloadAsync(model, progress);
        download.Stop();

        await Assert.That(store.IsDownloaded(model)).IsTrue();
        await Assert.That(await store.VerifyAsync(model)).IsTrue();

        var cache = services.GetRequiredService<WhisperFactoryCache>();
        var load = Stopwatch.StartNew();
        await cache.PrepareAsync();
        load.Stop();

        var transcriber = services.GetRequiredService<IWhisperTranscriber>();
        var percent = new ListProgress<double>();
        var result = await transcriber.TranscribeFileAsync(sample!, new WhisperTranscriptionOptions { Language = "en", Progress = percent });

        Console.WriteLine($"OS/arch: {System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier}");
        Console.WriteLine($"Model path: {store.GetModelPath(model)}");
        Console.WriteLine($"Download: {(progress.Reports.Count > 1 ? $"{download.Elapsed.TotalSeconds:0.0}s, {progress.Reports.Count} progress reports" : "already cached")}");
        Console.WriteLine($"Runtime: {WhisperFactoryCache.LoadedRuntime} | {cache.RuntimeInfo}");
        Console.WriteLine($"Model load: {load.Elapsed.TotalMilliseconds:0} ms");
        Console.WriteLine($"Audio: {result.AudioDuration.TotalSeconds:0.00}s, transcribed in {result.ProcessingTime.TotalMilliseconds:0} ms (language {result.Language})");
        Console.WriteLine($"Text: {result.Text}");
        foreach (var segment in result.Segments)
            Console.WriteLine($"  [{segment.Start:mm\\:ss\\.ff} - {segment.End:mm\\:ss\\.ff}] {segment.Text} (p={segment.Probability:0.00})");

        await Assert.That(result.Text.ToLowerInvariant()).Contains("milk");
        await Assert.That(result.Segments).IsNotEmpty();
        await Assert.That(percent.Reports.Last()).IsEqualTo(1d);
        await services.DisposeAsync();
    }

    [Test]
    public async Task LiveProviderRecognizesAPcmStream()
    {
        Skip.Unless(Enabled, "Set SHINY_WHISPER_E2E=1 to download Tiny and run a real transcription.");

        var sample = Environment.GetEnvironmentVariable("SHINY_WHISPER_SAMPLE") ?? GenerateSample();
        Skip.When(sample == null, "No sample available.");

        // What the microphone delivers: 16 kHz 16-bit mono PCM, followed by enough silence to end the utterance.
        var samples = await WhisperAudio.ReadWavFileAsync(sample!);
        var pcm = new byte[(samples.Length + WhisperAudio.SampleRate * 3) * 2];
        for (var i = 0; i < samples.Length; i++)
            System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * 2), (short)Math.Clamp(samples[i] * 32767f, short.MinValue, short.MaxValue));

        var services = new ServiceCollection()
            .AddLogging()
            .AddWhisperSpeechToText(new WhisperConfig { ModelType = GgmlType.Tiny, Language = "en" })
            .BuildServiceProvider();

        var provider = services.GetRequiredService<WhisperSpeechToTextProvider>();
        var results = new List<SpeechRecognitionResult>();
        await foreach (var result in provider.RecognizeAsync(new MemoryStream(pcm), new SpeechRecognitionOptions { SilenceTimeout = TimeSpan.FromSeconds(1) }))
            results.Add(result);

        Console.WriteLine($"Live: {String.Join(" | ", results.Select(x => x.Text))}");
        await Assert.That(results).IsNotEmpty();
        await Assert.That(String.Join(" ", results.Select(x => x.Text)).ToLowerInvariant()).Contains("milk");
        await services.DisposeAsync();
    }

    static string? GenerateSample()
    {
        if (!OperatingSystem.IsMacOS())
            return null;

        var path = Path.Combine(Path.GetTempPath(), "shiny-whisper-e2e.wav");
        var info = new ProcessStartInfo("say", ["-o", path, "--data-format=LEI16@22050", Sentence]) { UseShellExecute = false };
        using var process = Process.Start(info)!;
        process.WaitForExit();
        return process.ExitCode == 0 ? path : null;
    }
}
