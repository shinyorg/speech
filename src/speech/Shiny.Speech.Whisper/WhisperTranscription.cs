namespace Shiny.Speech.Whisper;

/// <summary>One decoded stretch of speech with its position in the audio.</summary>
/// <param name="Start">Where the segment starts in the audio.</param>
/// <param name="End">Where the segment ends in the audio.</param>
/// <param name="Text">The segment text (annotations removed when filtering is on).</param>
/// <param name="Probability">Average token probability, 0–1.</param>
public sealed record WhisperSegment(TimeSpan Start, TimeSpan End, string Text, float Probability);

/// <summary>The result of transcribing a file or buffer.</summary>
/// <param name="Text">All segments joined with spaces; empty when no speech was found.</param>
/// <param name="Segments">The segments with timestamps.</param>
/// <param name="Language">The language Whisper transcribed (detected when the language was <c>"auto"</c>).</param>
/// <param name="AudioDuration">Length of the audio.</param>
/// <param name="ProcessingTime">Wall-clock time spent transcribing (excluding model download and load).</param>
public sealed record WhisperTranscription(
    string Text,
    IReadOnlyList<WhisperSegment> Segments,
    string? Language,
    TimeSpan AudioDuration,
    TimeSpan ProcessingTime
)
{
    /// <summary>True when Whisper found speech.</summary>
    public bool HasSpeech => this.Text.Length > 0;
}
