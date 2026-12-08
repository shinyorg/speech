using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Shiny.Speech.Parakeet;

namespace Shiny.Speech.Tests.Parakeet;

/// <summary>
/// A real model load and transcription. Skipped unless <c>SHINY_PARAKEET_E2E=1</c>: it uses the model folder in
/// <c>SHINY_PARAKEET_MODEL</c> when set, else downloads Parakeet v3 (about 670 MB) into the default folder once. Audio
/// is generated with <c>say</c> on macOS (at 22.05 kHz, so the resampler is exercised too), or taken from
/// <c>SHINY_PARAKEET_SAMPLE</c>.
/// </summary>
public class ParakeetEndToEndTests
{
    static bool Enabled => Environment.GetEnvironmentVariable("SHINY_PARAKEET_E2E") == "1";

    [Test]
    public async Task TranscribesAFile()
    {
        Skip.Unless(Enabled, "Set SHINY_PARAKEET_E2E=1 to load Parakeet and run a real transcription.");
        var sample = Environment.GetEnvironmentVariable("SHINY_PARAKEET_SAMPLE") ?? Say("Remember to buy milk and eggs on the way home.");
        Skip.When(sample == null, "No sample: set SHINY_PARAKEET_SAMPLE to a WAV file (or run on macOS, where `say` makes one).");

        var config = new ParakeetConfig { ModelPath = Environment.GetEnvironmentVariable("SHINY_PARAKEET_MODEL") };
        await using var services = new ServiceCollection().AddLogging().AddParakeetTranscriber(config).BuildServiceProvider();

        var load = Stopwatch.StartNew();
        await services.GetRequiredService<ParakeetRecognizerCache>().PrepareAsync();
        load.Stop();

        var transcriber = services.GetRequiredService<IParakeetTranscriber>();
        var result = await transcriber.TranscribeFileAsync(sample!);
        Console.WriteLine($"Load {load.ElapsedMilliseconds} ms; {result.AudioDuration.TotalSeconds:0.0}s of audio in {result.ProcessingTime.TotalMilliseconds:0} ms: {result.Text}");

        await Assert.That(result.Text.ToLowerInvariant()).Contains("milk");
        await Assert.That(result.ProcessingTime).IsLessThan(result.AudioDuration);
    }

    [Test]
    public async Task UnloadsWhenIdleAndLoadsAgain()
    {
        Skip.Unless(Enabled, "Set SHINY_PARAKEET_E2E=1 to load Parakeet.");
        var sample = Environment.GetEnvironmentVariable("SHINY_PARAKEET_SAMPLE") ?? Say("Testing one two three.");
        Skip.When(sample == null, "No sample.");

        var config = new ParakeetConfig { ModelPath = Environment.GetEnvironmentVariable("SHINY_PARAKEET_MODEL"), UnloadAfter = TimeSpan.FromMilliseconds(300) };
        await using var services = new ServiceCollection().AddLogging().AddParakeetTranscriber(config).BuildServiceProvider();
        var cache = services.GetRequiredService<ParakeetRecognizerCache>();
        var transcriber = services.GetRequiredService<IParakeetTranscriber>();

        await transcriber.TranscribeFileAsync(sample!);
        await Assert.That(cache.IsLoaded).IsTrue();
        await Task.Delay(1000);
        await Assert.That(cache.IsLoaded).IsFalse();
        var again = await transcriber.TranscribeFileAsync(sample!);
        await Assert.That(again.HasSpeech).IsTrue();
    }

    [Test]
    public async Task AQuickTapIsNotAnError()
    {
        Skip.Unless(Enabled, "Set SHINY_PARAKEET_E2E=1 to load Parakeet.");
        var config = new ParakeetConfig { ModelPath = Environment.GetEnvironmentVariable("SHINY_PARAKEET_MODEL") };
        await using var services = new ServiceCollection().AddLogging().AddParakeetTranscriber(config).BuildServiceProvider();
        var transcriber = services.GetRequiredService<IParakeetTranscriber>();

        // A push-to-talk key let go almost at once: the Core ML runtime refuses under 0.3 s unless padded.
        foreach (var ms in new[] { 20, 100, 250 })
        {
            var result = await transcriber.TranscribeSamplesAsync(new float[16 * ms]);
            await Assert.That(result.HasSpeech).IsFalse();
        }
    }

    static string? Say(string text)
    {
        if (!OperatingSystem.IsMacOS())
            return null;
        var folder = Path.Combine(Path.GetTempPath(), "shiny-parakeet-tests");
        Directory.CreateDirectory(folder);
        var aiff = Path.Combine(folder, $"{Math.Abs(text.GetHashCode())}.aiff");
        var wav = Path.ChangeExtension(aiff, ".wav");
        Run("say", $"-o \"{aiff}\" \"{text}\"");
        Run("afconvert", $"-f WAVE -d LEI16@22050 -c 1 \"{aiff}\" \"{wav}\"");
        return File.Exists(wav) ? wav : null;
    }

    static void Run(string file, string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo(file, arguments) { RedirectStandardOutput = true, RedirectStandardError = true });
        process?.WaitForExit(30_000);
    }
}
