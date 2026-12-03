namespace Shiny.Speech.Whisper;

/// <summary>
/// Per-call options for <see cref="IWhisperTranscriber"/>. Anything left <c>null</c> falls back to
/// <see cref="WhisperConfig"/>.
/// </summary>
public record WhisperTranscriptionOptions
{
    /// <summary>Language code (<c>"en"</c>, <c>"de"</c>) or <c>"auto"</c> to detect it. Default: <see cref="WhisperConfig.Language"/>.</summary>
    public string? Language { get; init; }

    /// <summary>Translate the speech to English instead of transcribing it. Default: <see cref="WhisperConfig.Translate"/>.</summary>
    public bool? Translate { get; init; }

    /// <summary>Vocabulary hint for the decoder (names, jargon). Default: <see cref="WhisperConfig.InitialPrompt"/>.</summary>
    public string? InitialPrompt { get; init; }

    /// <summary>Strip <c>[BLANK_AUDIO]</c> / <c>(music)</c> style annotations. Default: <see cref="WhisperConfig.FilterNonSpeechAnnotations"/>.</summary>
    public bool? FilterNonSpeechAnnotations { get; init; }

    /// <summary>
    /// Reports transcription progress from 0 to 1 (whisper.cpp reports in whole percent). Model
    /// download and load are not included; call <see cref="WhisperFactoryCache.PrepareAsync"/> first
    /// to report those separately.
    /// </summary>
    public IProgress<double>? Progress { get; init; }

    /// <summary>Called for each segment as it is decoded, before the call completes — for showing text as it arrives.</summary>
    public Action<WhisperSegment>? SegmentReceived { get; init; }
}
