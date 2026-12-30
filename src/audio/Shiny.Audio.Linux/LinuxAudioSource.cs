using Microsoft.Extensions.Logging;
using Shiny.Audio.Interop;

namespace Shiny.Audio;

/// <summary>
/// Microphone capture on Linux over PulseAudio/PipeWire, falling back to ALSA.
/// </summary>
/// <remarks>
/// The stream is opened at exactly the 16kHz/16-bit/mono the <see cref="IAudioSource"/> contract
/// promises; both backends resample from whatever the hardware actually runs at, so no conversion
/// happens in managed code.
/// </remarks>
public class LinuxAudioSource(ILogger<LinuxAudioSource> logger) : IAudioSource
{
    const int SampleRate = 16000;
    const int ChannelCount = 1;

    /// <summary>20ms of audio — small enough to keep the meter responsive, large enough to keep syscalls cheap.</summary>
    const int ChunkBytes = SampleRate / 50 * 2 * ChannelCount;

    PcmStream? stream;
    CaptureSink? sink;
    Thread? captureThread;
    CancellationTokenSource? cts;

    public event EventHandler<double>? InputLevelChanged;

    /// <summary>Linux has no runtime microphone permission gate — access is a filesystem/group concern.</summary>
    public Task<AccessState> RequestAccess() => Task.FromResult(
        PcmStream.Backend == LinuxAudioBackend.None ? AccessState.NotSupported : AccessState.Available
    );

    public Task<Stream> StartCaptureAsync(AudioCaptureOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (this.stream != null)
            throw new InvalidOperationException("Capture is already running. Call StopCaptureAsync() first.");

        var device = ResolveCaptureDevice(options);
        this.stream = PcmStream.OpenCapture(SampleRate, ChannelCount, device);
        this.sink = new CaptureSink(options, level => this.InputLevelChanged?.Invoke(this, level), SampleRate);

        // Linked so cancelling the caller's token ends capture, as well as StopCaptureAsync().
        this.cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var token = this.cts.Token;
        var pcm = this.stream;
        var target = this.sink;

        // A dedicated thread, not the thread pool: both backends block in native code for the whole
        // capture session, which would pin a pool thread for the duration.
        this.captureThread = new Thread(() => this.Pump(pcm, target, token))
        {
            IsBackground = true,
            Name = "Shiny.Audio Linux capture"
        };
        this.captureThread.Start();

        logger.LogDebug("Linux audio capture started on {Backend} (device: {Device})", PcmStream.Backend, device ?? "default");
        return Task.FromResult(this.sink.Stream);
    }

    void Pump(PcmStream pcm, CaptureSink sink, CancellationToken token)
    {
        var buffer = new byte[ChunkBytes];

        try
        {
            while (!token.IsCancellationRequested)
            {
                var read = pcm.Read(buffer, buffer.Length);
                if (read <= 0)
                    continue;   // an xrun the backend already recovered from

                if (!sink.Write(buffer, 0, read))
                    break;      // consumer went away
            }
        }
        catch (ObjectDisposedException)
        {
            // Stop() disposed the pipe out from under us — expected.
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogError(ex, "Linux audio capture failed");
        }
        finally
        {
            // Freed here, on the thread that reads it, once no read is under way: freeing a pa_simple stream (or an
            // ALSA PCM) while another thread is blocked reading it is a use-after-free that aborts the process.
            pcm.Dispose();
        }
    }

    /// <summary>
    /// A chosen microphone wins, the first of them connected (see <see cref="LinuxAudioDevices.FirstConnected"/>):
    /// its <see cref="AudioDevice.Id"/> is the PulseAudio source (or ALSA PCM) name, which both backends open
    /// directly. Otherwise, PulseAudio exposes voice processing
    /// as a separate virtual source published by <c>module-echo-cancel</c>, so honouring the request
    /// means selecting that source when the user has loaded the module. Where it isn't loaded we
    /// capture raw, matching the best-effort contract on <see cref="AudioProcessingOptions"/>.
    /// </summary>
    static string? ResolveCaptureDevice(AudioCaptureOptions options)
    {
        if (LinuxAudioDevices.FirstConnected(AudioDeviceIo.Input, options.PreferredInputs) is { } chosen)
            return chosen.Id;

        var processing = options.Processing;
        if (processing?.AnyEnabled != true || PcmStream.Backend != LinuxAudioBackend.PulseAudio)
            return null;

        var devices = PulseIntrospect.GetDevices(out _, out _);
        return devices
            .FirstOrDefault(x => x.IsInput && x.Name.Contains("echo-cancel", StringComparison.OrdinalIgnoreCase))
            ?.Name;
    }

    public async Task StopCaptureAsync()
    {
        if (this.cts == null)
            return;

        await this.cts.CancelAsync();

        // The pump frees the stream itself as it ends, after the read it's in returns (20 ms of audio at most while
        // the stream runs). Never freed from here: neither backend's read can be woken by freeing the stream under
        // it, and doing so aborts the process. A read that outlasts the wait frees it when it returns.
        this.stream = null;
        if (this.captureThread != null)
        {
            this.captureThread.Join(TimeSpan.FromSeconds(2));
            this.captureThread = null;
        }

        this.sink?.Dispose();
        this.sink = null;

        this.cts.Dispose();
        this.cts = null;

        logger.LogDebug("Linux audio capture stopped");
    }

    public async ValueTask DisposeAsync()
    {
        await this.StopCaptureAsync();
        GC.SuppressFinalize(this);
    }
}
