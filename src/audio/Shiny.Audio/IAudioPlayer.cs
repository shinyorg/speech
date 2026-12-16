namespace Shiny.Audio;

/// <summary>
/// Platform-specific audio playback.
/// </summary>
public interface IAudioPlayer : IAsyncDisposable
{
    /// <summary>
    /// Start an audio stream (e.g. MP3) and return as soon as it is playing, with a handle you can
    /// stop on its own.
    /// </summary>
    /// <remarks>
    /// Clips play concurrently — starting one does not stop the others. Await
    /// <see cref="IAudioPlayback.Completion"/> to know when this one finishes.
    /// </remarks>
    Task<IAudioPlayback> StartAsync(Stream audioStream, CancellationToken cancellationToken = default);

    /// <summary>
    /// Start an audio stream (e.g. MP3) as <see cref="StartAsync(Stream, CancellationToken)"/> does, played as the
    /// options say: to the first connected of <see cref="AudioPlaybackOptions.OutputDevices"/>.
    /// </summary>
    /// <remarks>
    /// Every player in this library honours the options where its platform can (see
    /// <see cref="AudioPlaybackOptions.OutputDevices"/>). A player written before the options existed ignores them and
    /// plays to the system default, which is what this default implementation does.
    /// </remarks>
    Task<IAudioPlayback> StartAsync(Stream audioStream, AudioPlaybackOptions options, CancellationToken cancellationToken = default)
        => this.StartAsync(audioStream, cancellationToken);

    /// <summary>
    /// Start audio from a remote URL (<c>http</c>/<c>https</c>) or a local file path and return as
    /// soon as it is playing, with a handle you can stop on its own. The platform determines how to
    /// load the source — you never need to build a platform-specific file URI.
    /// </summary>
    /// <param name="source">An absolute <c>http</c>/<c>https</c> URL, or a local file system path.</param>
    Task<IAudioPlayback> StartAsync(string source, CancellationToken cancellationToken = default)
        => PlaybackSource.StartResolvedAsync(this, source, cancellationToken);

    /// <summary>
    /// Play an audio stream (e.g. MP3) and wait for it to finish, stop, or be cancelled.
    /// </summary>
    /// <remarks>
    /// Anything already playing keeps playing — call <see cref="StopAsync"/> first if this clip
    /// should be the only one, or use <see cref="StartAsync(Stream, CancellationToken)"/> when you
    /// want to keep control of the clip instead of waiting on it.
    /// </remarks>
    async Task PlayAsync(Stream audioStream, CancellationToken cancellationToken = default)
    {
        await using var playback = await this.StartAsync(audioStream, cancellationToken).ConfigureAwait(false);
        await playback.Completion.ConfigureAwait(false);
    }

    /// <summary>
    /// Play an audio stream as the options say (see <see cref="StartAsync(Stream, AudioPlaybackOptions, CancellationToken)"/>)
    /// and wait for it to finish, stop, or be cancelled.
    /// </summary>
    async Task PlayAsync(Stream audioStream, AudioPlaybackOptions options, CancellationToken cancellationToken = default)
    {
        await using var playback = await this.StartAsync(audioStream, options, cancellationToken).ConfigureAwait(false);
        await playback.Completion.ConfigureAwait(false);
    }

    /// <summary>
    /// Play audio from a remote URL (<c>http</c>/<c>https</c>) or a local file path and wait for it
    /// to finish, stop, or be cancelled. Anything already playing keeps playing.
    /// </summary>
    /// <param name="source">An absolute <c>http</c>/<c>https</c> URL, or a local file system path.</param>
    async Task PlayAsync(string source, CancellationToken cancellationToken = default)
    {
        await using var playback = await this.StartAsync(source, cancellationToken).ConfigureAwait(false);
        await playback.Completion.ConfigureAwait(false);
    }

    /// <summary>
    /// Every playback currently running, oldest first. Stop one of these to cancel a single clip;
    /// use <see cref="StopAsync"/> to cancel the lot.
    /// </summary>
    IReadOnlyList<IAudioPlayback> Active { get; }

    /// <summary>
    /// Stop every playback this player started.
    /// </summary>
    Task StopAsync();

    /// <summary>
    /// Whether at least one clip is currently playing.
    /// </summary>
    bool IsPlaying { get; }

    /// <summary>
    /// True when the platform can emit <see cref="AudioLevelChanged"/> samples during playback.
    /// </summary>
    bool IsPlayerAnalysisSupported { get; }

    /// <summary>
    /// Fires periodically during playback with the current output level normalized to 0.0 - 1.0.
    /// Only fires on platforms where <see cref="IsPlayerAnalysisSupported"/> is true.
    /// <para>
    /// There is one level stream for the player, not one per clip: while several clips overlap the
    /// value is the loudest of them, which is what a VU meter should show.
    /// </para>
    /// </summary>
    event EventHandler<double>? AudioLevelChanged;

    /// <summary>
    /// Gets a value indicating whether <b>setting</b> <see cref="Volume"/> is supported on the current platform.
    /// </summary>
    /// <remarks>
    /// Reading <see cref="Volume"/> and observing <see cref="VolumeChanged"/> work on every platform that has an
    /// <see cref="IAudioPlayer"/>. Only <i>setting</i> is platform-limited:
    /// <list type="bullet">
    /// <item><description><b>Android</b>: <c>true</c> — writes the system <c>STREAM_MUSIC</c> level.</description></item>
    /// <item><description><b>Windows</b>: <c>true</c> — writes the default render endpoint's master volume.</description></item>
    /// <item><description><b>macOS</b>: <c>true</c> when the current default output device exposes a settable virtual
    /// main volume (most built-in and USB devices do; some HDMI/aggregate devices do not).</description></item>
    /// <item><description><b>Browser (WebAssembly)</b>: <c>true</c> — writes the app's own media-element volume
    /// (browsers sandbox the OS volume, so this is per-app, not device-wide).</description></item>
    /// <item><description><b>iOS / Mac Catalyst</b>: <c>false</c> — Apple exposes no supported API to change the
    /// system volume; the setter throws <see cref="NotSupportedException"/>.</description></item>
    /// </list>
    /// Always check this before assigning <see cref="Volume"/>.
    /// </remarks>
    bool IsVolumeControlSupported { get; }

    /// <summary>
    /// Gets or sets the playback volume, normalized 0.0–1.0.
    /// </summary>
    /// <remarks>
    /// On device platforms (Android, Apple, Windows) this is the <b>system media volume</b> — the same level the
    /// hardware buttons control — and is independent of any per-utterance volume set on a TTS request. In the
    /// browser it is the app's own media-element volume (browsers do not expose the OS volume).
    /// <para>
    /// Reading works wherever an <see cref="IAudioPlayer"/> exists. Setting is only supported where
    /// <see cref="IsVolumeControlSupported"/> is <c>true</c>; on iOS / Mac Catalyst the setter throws
    /// <see cref="NotSupportedException"/> — let the user adjust volume with the hardware buttons or an
    /// <c>MPVolumeView</c>. On Android the underlying stream is integer-stepped, so a value you set is quantized to
    /// the nearest step and reading it back may differ slightly.
    /// </para>
    /// </remarks>
    /// <exception cref="NotSupportedException">Thrown by the setter on iOS / Mac Catalyst; guard with <see cref="IsVolumeControlSupported"/>.</exception>
    float Volume { get; set; }

    /// <summary>
    /// Raised when the volume changes — via the hardware buttons, the OS volume UI, or a successful
    /// <see cref="Volume"/> set. The argument is the new volume normalized 0.0–1.0.
    /// </summary>
    event EventHandler<float>? VolumeChanged;
}
