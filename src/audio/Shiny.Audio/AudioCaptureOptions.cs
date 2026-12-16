namespace Shiny.Audio;

/// <summary>
/// Everything a capture session can be configured with: the platform's own voice processing, and a
/// chain of DSP effects applied to the PCM before it reaches you.
/// </summary>
public record AudioCaptureOptions
{
    /// <summary>
    /// Platform voice-processing effects (echo cancellation, noise suppression, automatic gain
    /// control) and route preferences. <c>null</c> captures raw input.
    /// </summary>
    public AudioProcessingOptions? Processing { get; init; }

    /// <summary>
    /// Effects applied to every captured buffer, in order, before it is written to the returned
    /// stream and before the level reported by <see cref="IAudioSource.InputLevelChanged"/> — so a
    /// meter shows what you will actually hear.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Keep the chain reference: toggling an effect or moving a parameter takes effect on the next
    /// buffer, with no need to restart capture. See <see cref="AudioEffectChain"/>.
    /// </para>
    /// <para>
    /// <b>Do not use this on audio bound for speech recognition.</b> Pitch, reverb and the rest
    /// destroy recognition and wake-word accuracy — for the same reason
    /// <see cref="AudioProcessingOptions.Analysis"/> exists, only more so.
    /// </para>
    /// </remarks>
    public AudioEffectChain? Effects { get; init; }

    /// <summary>
    /// The microphone to capture from — one of <see cref="IAudioDevices.GetInputs"/>. <c>null</c> uses
    /// the system default input. Honoured on macOS, Windows and Linux (and as the preferred input on
    /// iOS/Mac Catalyst and Android); a device that has since gone away falls back to the default.
    /// </summary>
    /// <remarks>
    /// A shortcut for a one-item <see cref="InputDevices"/>: when <see cref="InputDevices"/> has any entry it wins and
    /// this is ignored.
    /// </remarks>
    public AudioDevice? InputDevice { get; init; }

    /// <summary>
    /// The microphones to capture from in order of preference, each one of <see cref="IAudioDevices.GetInputs"/>: the
    /// first one connected when capture starts is used, and the system default when none of them is (see
    /// <see cref="AudioDevicePreference"/>). <c>null</c> or empty falls back to <see cref="InputDevice"/>. Honoured on
    /// macOS, Windows, Linux and Android, and as the preferred input on iOS / Mac Catalyst; ignored in the browser.
    /// </summary>
    public IReadOnlyList<AudioDevice>? InputDevices { get; init; }

    /// <summary>
    /// The preference list capture works from: <see cref="InputDevices"/> when it has any entry, else
    /// <see cref="InputDevice"/> as a one-item list, else empty (the system default).
    /// </summary>
    public IReadOnlyList<AudioDevice> PreferredInputs => AudioDevicePreference.Ordered(this.InputDevices, this.InputDevice);

    /// <summary>Capture raw input with no processing and no effects.</summary>
    public static AudioCaptureOptions None => new();
}
