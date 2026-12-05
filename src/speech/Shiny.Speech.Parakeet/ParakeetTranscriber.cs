using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Shiny.Speech.Parakeet;

/// <summary>Default <see cref="IParakeetTranscriber"/>.</summary>
public class ParakeetTranscriber : IParakeetTranscriber
{
    readonly ParakeetConfig config;
    readonly ParakeetRecognizerCache models;
    readonly ILogger logger;

    public ParakeetTranscriber(ParakeetConfig config, ParakeetRecognizerCache models, ILogger<ParakeetTranscriber>? logger = null)
    {
        this.config = config;
        this.models = models;
        this.logger = (ILogger?)logger ?? NullLogger.Instance;
    }

    public async Task<ParakeetTranscription> TranscribeFileAsync(string path, CancellationToken cancellationToken = default)
    {
        var samples = await ParakeetAudio.ReadWavFileAsync(path, cancellationToken).ConfigureAwait(false);
        return await this.TranscribeSamplesAsync(samples, ParakeetAudio.SampleRate, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ParakeetTranscription> TranscribeAsync(Stream wavStream, CancellationToken cancellationToken = default)
    {
        var samples = await ParakeetAudio.ReadWavAsync(wavStream, cancellationToken).ConfigureAwait(false);
        return await this.TranscribeSamplesAsync(samples, ParakeetAudio.SampleRate, cancellationToken).ConfigureAwait(false);
    }

    public Task<ParakeetTranscription> TranscribePcm16Async(ReadOnlyMemory<byte> pcm, int sampleRate, int channels = 1, CancellationToken cancellationToken = default)
        => this.TranscribeSamplesAsync(ParakeetAudio.FromPcm16(pcm.Span, sampleRate, channels), ParakeetAudio.SampleRate, cancellationToken);

    public async Task<ParakeetTranscription> TranscribeSamplesAsync(ReadOnlyMemory<float> samples, int sampleRate = ParakeetAudio.SampleRate, CancellationToken cancellationToken = default)
    {
        // The model reads 16 kHz; resampled here rather than by sherpa-onnx, which logs every time it does.
        var audio = sampleRate == ParakeetAudio.SampleRate ? samples.ToArray() : ParakeetAudio.Resample(samples.ToArray(), sampleRate, ParakeetAudio.SampleRate);
        var duration = TimeSpan.FromSeconds((double)audio.Length / ParakeetAudio.SampleRate);
        if (audio.Length == 0)
            return new ParakeetTranscription("", duration, TimeSpan.Zero);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(this.config.TranscriptionTimeout);
        var stopwatch = new Stopwatch();
        var text = await this.models.UseAsync(recognizer =>
        {
            stopwatch.Start();
            using var stream = recognizer.CreateStream();
            stream.AcceptWaveform(ParakeetAudio.SampleRate, audio);
            recognizer.Decode(stream);
            stopwatch.Stop();
            return ParakeetText.Clean(stream.Result.Text);
        }, timeout.Token).ConfigureAwait(false);

        this.logger.LogDebug("Transcribed {Duration} of audio in {Elapsed}", duration, stopwatch.Elapsed);
        return new ParakeetTranscription(text, duration, stopwatch.Elapsed);
    }
}
