using System.Text.RegularExpressions;

namespace Shiny.Speech.Whisper;

/// <summary>Text clean-up shared by live recognition and file transcription.</summary>
public static partial class WhisperText
{
    // [BLANK_AUDIO], (wind blowing), ♪ music ♪ — Whisper's non-speech annotations.
    [GeneratedRegex(@"\[[^\]]*\]|\([^)]*\)|♪[^♪]*♪|♪")]
    private static partial Regex NonSpeechAnnotation();

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex RepeatedWhitespace();

    /// <summary>
    /// Strips Whisper's bracketed non-speech annotations (<c>[BLANK_AUDIO]</c>, <c>(wind blowing)</c>,
    /// <c>♪ … ♪</c>) and collapses the whitespace they leave. Returns an empty string when nothing
    /// but annotations remains.
    /// </summary>
    public static string RemoveNonSpeechAnnotations(string text)
    {
        var stripped = NonSpeechAnnotation().Replace(text, " ");
        return RepeatedWhitespace().Replace(stripped, " ").Trim();
    }

    internal static string Clean(string text, bool filterAnnotations)
        => filterAnnotations ? RemoveNonSpeechAnnotations(text) : text.Trim();
}
