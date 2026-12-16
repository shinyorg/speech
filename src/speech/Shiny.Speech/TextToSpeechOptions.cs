using System.Globalization;
using Shiny.Audio;

namespace Shiny.Speech;

public record TextToSpeechOptions
{
    public CultureInfo? Culture { get; init; }
    public VoiceInfo? Voice { get; init; }
    public float SpeechRate { get; init; } = 1.0f;
    public float Pitch { get; init; } = 1.0f;
    public float Volume { get; init; } = 1.0f;

    /// <summary>
    /// Portable emotional direction for this utterance. Each provider projects it into whatever
    /// it supports — ElevenLabs inline audio tags, Typecast emotion presets, Azure
    /// <c>mstts:express-as</c>, OpenAI instructions — and providers with no expressive control
    /// ignore it. Takes precedence over any annotation found in the text itself.
    /// </summary>
    public SpeechTone? Tone { get; init; }

    /// <summary>
    /// What to do with bracketed annotations (<c>[excited]</c>) in the text. Defaults to
    /// <see cref="SpeechAnnotationHandling.Auto"/>, which promotes them to a <see cref="Tone"/> and
    /// strips them for providers that would otherwise speak them aloud.
    /// </summary>
    public SpeechAnnotationHandling AnnotationHandling { get; init; } = SpeechAnnotationHandling.Auto;

    /// <summary>
    /// The speakers to speak through in order of preference, each one of <see cref="IAudioDevices.GetOutputs"/>: the
    /// first one connected when speech starts is used, and the system default when none of them is (the rule is
    /// <see cref="AudioDevicePreference"/>'s). <c>null</c> or empty speaks through the system default.
    /// <para>
    /// Honoured by every cloud provider (played through <see cref="IAudioPlayer"/> with
    /// <see cref="AudioPlaybackOptions.OutputDevices"/>, so wherever that player honours it), by the native macOS
    /// synthesizer (its <c>AVAudioEngine</c>'s output) and by the native Windows synthesizer (its
    /// <c>MediaPlayer.AudioDevice</c>). <b>Ignored on iOS / Mac Catalyst</b>, where speech follows the audio session's
    /// route, <b>on Android</b>, whose <c>TextToSpeech</c> engine plays through the system's route, and in the browser.
    /// </para>
    /// </summary>
    public IReadOnlyList<AudioDevice>? OutputDevices { get; init; }
}
