using Shiny.Speech.Whisper;

namespace Shiny.Speech.Tests.Whisper;

public class WhisperTextTests
{
    [Test]
    [Arguments("[BLANK_AUDIO]", "")]
    [Arguments(" (wind blowing) ", "")]
    [Arguments("♪ la la la ♪", "")]
    [Arguments("♪", "")]
    [Arguments("Hello [MUSIC] world", "Hello world")]
    [Arguments("Buy milk (coughs) and eggs.", "Buy milk and eggs.")]
    [Arguments("  Plain speech.  ", "Plain speech.")]
    public async Task RemoveNonSpeechAnnotations(string input, string expected)
        => await Assert.That(WhisperText.RemoveNonSpeechAnnotations(input)).IsEqualTo(expected);

    [Test]
    public async Task Clean_KeepsAnnotationsWhenFilteringIsOff()
        => await Assert.That(WhisperText.Clean(" [BLANK_AUDIO] ", false)).IsEqualTo("[BLANK_AUDIO]");
}
