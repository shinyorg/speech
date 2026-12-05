namespace Shiny.Speech.Parakeet;

/// <summary>
/// Transcribes recorded audio (files, streams or sample buffers) with the configured Parakeet model: push to talk
/// (keep the audio while the key is held, transcribe it when it's let go) and voice notes. Shares the loaded model
/// with live recognition.
/// </summary>
public interface IParakeetTranscriber
{
    /// <summary>Transcribes a WAV file of any sample rate and channel count (PCM 8/16/24/32-bit or IEEE float).</summary>
    /// <exception cref="NotSupportedException">The file is not uncompressed WAV.</exception>
    /// <exception cref="FileNotFoundException">The model isn't downloaded and auto-download is off.</exception>
    Task<ParakeetTranscription> TranscribeFileAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>Transcribes a WAV stream positioned at its RIFF header.</summary>
    Task<ParakeetTranscription> TranscribeAsync(Stream wavStream, CancellationToken cancellationToken = default);

    /// <summary>Transcribes mono float samples in [-1, 1] at a sample rate (16 kHz is what the model reads; others are resampled).</summary>
    Task<ParakeetTranscription> TranscribeSamplesAsync(ReadOnlyMemory<float> samples, int sampleRate = ParakeetAudio.SampleRate, CancellationToken cancellationToken = default);

    /// <summary>Transcribes 16-bit little-endian PCM, as a microphone delivers it.</summary>
    Task<ParakeetTranscription> TranscribePcm16Async(ReadOnlyMemory<byte> pcm, int sampleRate, int channels = 1, CancellationToken cancellationToken = default);
}

/// <summary>The result of a transcription.</summary>
/// <param name="Text">What was said, with punctuation and capitals; empty when nothing was heard.</param>
/// <param name="AudioDuration">How long the audio was.</param>
/// <param name="ProcessingTime">How long decoding took (not the model's download or load).</param>
public sealed record ParakeetTranscription(string Text, TimeSpan AudioDuration, TimeSpan ProcessingTime)
{
    /// <summary>Speech was heard.</summary>
    public bool HasSpeech => this.Text.Length > 0;
}
