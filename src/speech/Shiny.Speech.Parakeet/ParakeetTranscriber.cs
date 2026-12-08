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
        // The model reads 16 kHz; resampled here, the same for both runtimes (sherpa-onnx would log every time it did).
        var audio = sampleRate == ParakeetAudio.SampleRate ? samples.ToArray() : ParakeetAudio.Resample(samples.ToArray(), sampleRate, ParakeetAudio.SampleRate);
        var duration = TimeSpan.FromSeconds((double)audio.Length / ParakeetAudio.SampleRate);
        if (audio.Length == 0)
            return new ParakeetTranscription("", duration, TimeSpan.Zero);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(this.config.TranscriptionTimeout);
        var (raw, elapsed) = await this.models.TranscribeAsync(audio, timeout.Token).ConfigureAwait(false);
        var text = ParakeetText.Clean(raw);

        this.logger.LogDebug("Transcribed {Duration} of audio in {Elapsed}", duration, elapsed);
        return new ParakeetTranscription(text, duration, elapsed);
    }
}
