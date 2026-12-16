namespace Shiny.Audio;

/// <summary>
/// How a clip is played: for now, where to. Passed to
/// <see cref="IAudioPlayer.StartAsync(Stream, AudioPlaybackOptions, CancellationToken)"/>.
/// </summary>
public record AudioPlaybackOptions
{
    /// <summary>
    /// The speakers to play to in order of preference, each one of <see cref="IAudioDevices.GetOutputs"/>: the first one
    /// connected when the clip starts is used, and the system default when none of them is (see
    /// <see cref="AudioDevicePreference"/>). <c>null</c> or empty plays to the system default.
    /// <para>
    /// Honoured on macOS (the player's output device), Windows (<c>MediaPlayer.AudioDevice</c>), Android 9+ (the
    /// player's preferred device) and Linux (the PulseAudio sink or ALSA PCM). <b>Ignored on iOS / Mac Catalyst</b>,
    /// where playback follows the audio session's route (the user's choice in Control Center), and in the browser.
    /// </para>
    /// </summary>
    public IReadOnlyList<AudioDevice>? OutputDevices { get; init; }

    /// <summary>The preference list playback works from: <see cref="OutputDevices"/>, or empty (the system default).</summary>
    public IReadOnlyList<AudioDevice> PreferredOutputs => AudioDevicePreference.Ordered(this.OutputDevices);

    /// <summary>Play to the system default.</summary>
    public static AudioPlaybackOptions None => new();
}
