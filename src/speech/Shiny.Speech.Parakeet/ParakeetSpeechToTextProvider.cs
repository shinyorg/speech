using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shiny.Speech.Cloud;

namespace Shiny.Speech.Parakeet;

/// <summary>
/// Speech-to-text provider that runs NVIDIA's Parakeet on the device: no cloud account, no network, and no dependency
/// on the OS recognizer. sherpa-onnx on macOS, Windows, Linux and Android; Core ML on the Neural Engine (through
/// FluidAudio) on iOS and Mac Catalyst 17 or later.
/// </summary>
/// <remarks>
/// <para>
/// Parakeet reads a whole stretch of speech at once, like Whisper, so live recognition splits the microphone's PCM on
/// pauses (an energy threshold over 20 ms frames) and decodes each utterance, giving one final
/// <see cref="SpeechRecognitionResult"/> per utterance and no partial results. Stopping mid-sentence still delivers
/// what was said.
/// </para>
/// <para>
/// It is much faster than Whisper at the same accuracy: measured on Apple silicon (CPU, 4 threads), 34 seconds of
/// speech decode in under a second, and Core ML on the Neural Engine is faster again. For push to talk, skip the pause splitting: keep the audio while the key is held
/// and hand it to <see cref="IParakeetTranscriber"/> when it's let go.
/// </para>
/// </remarks>
public class ParakeetSpeechToTextProvider : ISpeechToTextProvider
{
    const int SampleRate = 16000;
    const int FrameDurationMs = 20;
    const int FrameBytes = SampleRate * FrameDurationMs / 1000 * 2;

    readonly ParakeetConfig config;
    readonly IParakeetTranscriber transcriber;
    readonly ParakeetRecognizerCache models;
    readonly ILogger logger;

    public ParakeetSpeechToTextProvider(ParakeetConfig config, IParakeetTranscriber transcriber, ParakeetRecognizerCache models, ILogger<ParakeetSpeechToTextProvider>? logger = null)
    {
        this.config = config;
        this.transcriber = transcriber;
        this.models = models;
        this.logger = (ILogger?)logger ?? NullLogger.Instance;
    }

    public event EventHandler<SpeechRecognitionError>? Error;

    /// <summary>Downloads (if needed and allowed) and loads the model now, so the first utterance doesn't wait.</summary>
    public Task PrepareAsync(CancellationToken cancellationToken = default) => this.models.PrepareAsync(null, cancellationToken);

    public async IAsyncEnumerable<SpeechRecognitionResult> RecognizeAsync(
        Stream audioStream,
        SpeechRecognitionOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        options ??= new SpeechRecognitionOptions();
        var silenceTimeoutMs = (int)options.SilenceTimeout.TotalMilliseconds;
        if (silenceTimeoutMs <= 0)
            silenceTimeoutMs = 1200;

        // Loaded before listening, so the first utterance isn't held up by the model.
        await this.models.PrepareAsync(null, cancellationToken).ConfigureAwait(false);

        var utterance = new MemoryStream();
        var frame = new byte[FrameBytes];
        var silenceMs = 0;
        var speechMs = 0;
        var inSpeech = false;
        var ended = false;

        while (!ended)
        {
            int read;
            try
            {
                read = await ReadFrameAsync(audioStream, frame, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (read < FrameBytes)
                ended = true;
            if (read == 0)
                break;

            var loud = Rms(frame, read) > this.config.SilenceRmsThreshold;
            var flush = false;
            if (loud)
            {
                utterance.Write(frame, 0, read);
                speechMs += FrameDurationMs;
                silenceMs = 0;
                inSpeech = true;
                flush = speechMs >= this.config.MaxUtteranceDurationMs;
            }
            else if (inSpeech)
            {
                utterance.Write(frame, 0, read);
                silenceMs += FrameDurationMs;
                flush = silenceMs >= silenceTimeoutMs;
            }

            if (flush)
            {
                if (speechMs >= this.config.MinUtteranceDurationMs && await this.DecodeAsync(utterance).ConfigureAwait(false) is { } result)
                    yield return result;
                utterance.SetLength(0);
                inSpeech = false;
                speechMs = 0;
                silenceMs = 0;
            }
        }

        // Stopped mid-sentence: what was already said still comes through.
        if (utterance.Length > 0 && speechMs >= this.config.MinUtteranceDurationMs && await this.DecodeAsync(utterance).ConfigureAwait(false) is { } last)
            yield return last;
    }

    async Task<SpeechRecognitionResult?> DecodeAsync(MemoryStream pcm)
    {
        try
        {
            // Not the listening token: someone tapping Stop should still get what they said.
            var result = await this.transcriber.TranscribePcm16Async(pcm.GetBuffer().AsMemory(0, (int)pcm.Length), SampleRate).ConfigureAwait(false);
            return result.HasSpeech ? new SpeechRecognitionResult(result.Text, true, null) : null;
        }
        catch (Exception ex)
        {
            this.logger.LogWarning(ex, "Parakeet transcription failed");
            this.Error?.Invoke(this, new SpeechRecognitionError(ex.Message, ex));
            return null;
        }
    }

    static async Task<int> ReadFrameAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var n = await stream.ReadAsync(buffer.AsMemory(total, buffer.Length - total), cancellationToken).ConfigureAwait(false);
            if (n == 0)
                return total;
            total += n;
        }
        return total;
    }

    static int Rms(byte[] buffer, int length)
    {
        var samples = length / 2;
        if (samples == 0)
            return 0;
        long sum = 0;
        for (var i = 0; i + 1 < length; i += 2)
        {
            var sample = (short)(buffer[i] | (buffer[i + 1] << 8));
            sum += sample * sample;
        }
        return (int)Math.Sqrt(sum / (double)samples);
    }
}
