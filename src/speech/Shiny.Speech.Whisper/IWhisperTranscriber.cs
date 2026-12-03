namespace Shiny.Speech.Whisper;

/// <summary>
/// Transcribes recorded audio — files, streams or sample buffers — with the configured Whisper model.
/// Shares its loaded model with live recognition, so a model is loaded once per process.
/// </summary>
public interface IWhisperTranscriber
{
    /// <summary>
    /// Transcribes a WAV file of any sample rate and channel count (PCM 8/16/24/32-bit or IEEE float).
    /// It is converted to 16 kHz mono before decoding.
    /// </summary>
    /// <exception cref="NotSupportedException">The file is not uncompressed WAV.</exception>
    /// <exception cref="FileNotFoundException">The model is not downloaded and auto-download is off.</exception>
    Task<WhisperTranscription> TranscribeFileAsync(string path, WhisperTranscriptionOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Transcribes a WAV stream positioned at its RIFF header.</summary>
    Task<WhisperTranscription> TranscribeAsync(Stream wavStream, WhisperTranscriptionOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Transcribes 16 kHz mono float samples in [-1, 1] (see <see cref="WhisperAudio"/> to convert).</summary>
    Task<WhisperTranscription> TranscribeSamplesAsync(ReadOnlyMemory<float> samples, WhisperTranscriptionOptions? options = null, CancellationToken cancellationToken = default);
}
