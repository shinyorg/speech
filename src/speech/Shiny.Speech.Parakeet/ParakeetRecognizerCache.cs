using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Shiny.Speech.Parakeet;

/// <summary>
/// Loads the configured Parakeet model and keeps it loaded while it's used: one model per process (sherpa-onnx, or
/// Core ML on iOS and Mac Catalyst), shared by live recognition (<see cref="ParakeetSpeechToTextProvider"/>) and transcription
/// (<see cref="IParakeetTranscriber"/>), and let go after <see cref="ParakeetConfig.UnloadAfter"/> of no use.
/// Registered as a singleton.
/// </summary>
/// <remarks>
/// Decoding is one at a time: the recognizer is used under a lock, which also keeps it from being let go mid-decode.
/// A change of <see cref="ParakeetConfig.Model"/> takes effect at the next use, which loads the new model.
/// </remarks>
public sealed partial class ParakeetRecognizerCache : IDisposable
{
    readonly ParakeetConfig config;
    readonly IParakeetModelStore store;
    readonly ILogger logger;
    readonly SemaphoreSlim gate = new(1, 1);
    readonly Timer idle;
    IParakeetEngine? engine;
    string? loadedFrom;
    bool disposed;

    public ParakeetRecognizerCache(ParakeetConfig config, IParakeetModelStore store, ILogger<ParakeetRecognizerCache>? logger = null)
    {
        this.config = config;
        this.store = store;
        this.logger = (ILogger?)logger ?? NullLogger.Instance;
        this.idle = new Timer(_ => this.UnloadIfIdle(), null, Timeout.Infinite, Timeout.Infinite);
        AppDomain.CurrentDomain.ProcessExit += this.OnProcessExit;
    }

    /// <summary>The configured model is loaded now.</summary>
    public bool IsLoaded => this.engine != null && this.loadedFrom == this.store.ConfiguredModelDirectory;

    /// <summary>
    /// Downloads (when needed and allowed) and loads the configured model, so the first transcription doesn't wait for
    /// it. Call after the user picks a model, or when a push-to-talk key is first pressed.
    /// </summary>
    public async Task PrepareAsync(IProgress<ParakeetDownloadProgress>? downloadProgress = null, CancellationToken cancellationToken = default)
    {
        await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await this.LoadAsync(downloadProgress, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            this.gate.Release();
            this.ScheduleUnload();
        }
    }

    /// <summary>
    /// Decodes 16 kHz mono samples with the loaded model, loading it first if need be. One at a time. Returns the
    /// model's text and how long decoding took (not the download or load).
    /// </summary>
    internal async Task<(string Text, TimeSpan Elapsed)> TranscribeAsync(float[] samples, CancellationToken cancellationToken)
    {
        await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var engine = await this.LoadAsync(null, cancellationToken).ConfigureAwait(false);
            var stopwatch = Stopwatch.StartNew();
            var text = await engine.TranscribeAsync(samples, cancellationToken).ConfigureAwait(false);
            return (text, stopwatch.Elapsed);
        }
        finally
        {
            this.gate.Release();
            this.ScheduleUnload();
        }
    }

    async Task<IParakeetEngine> LoadAsync(IProgress<ParakeetDownloadProgress>? progress, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(this.disposed, this);
        var wanted = this.store.ConfiguredModelDirectory;
        if (this.engine != null && this.loadedFrom == wanted)
            return this.engine;

        this.Release();
        var directory = await this.store.ResolveAsync(progress, cancellationToken).ConfigureAwait(false);
        var started = Stopwatch.StartNew();
        this.engine = await ParakeetEngine.LoadAsync(directory, ParakeetModels.Get(this.config.Model), this.config, this.logger, cancellationToken).ConfigureAwait(false);
        this.loadedFrom = wanted;
        this.logger.LogInformation("Parakeet loaded in {Elapsed}", started.Elapsed);
        return this.engine;
    }

    void ScheduleUnload()
    {
        if (this.disposed || this.config.UnloadAfter is not { } after)
            return;
        this.idle.Change(after, Timeout.InfiniteTimeSpan);
    }

    void UnloadIfIdle()
    {
        // Busy decoding: it'll be scheduled again when that's done.
        if (!this.gate.Wait(0))
            return;
        try
        {
            if (this.engine != null)
                this.logger.LogInformation("Letting Parakeet go after {Idle} idle", this.config.UnloadAfter);
            this.Release();
        }
        finally
        {
            this.gate.Release();
        }
    }

    /// <summary>Lets the loaded model go now; the next use loads it again. Waits for a decode under way.</summary>
    public void Unload()
    {
        this.gate.Wait();
        try
        {
            this.Release();
        }
        finally
        {
            this.gate.Release();
        }
    }

    void Release()
    {
        this.engine?.Dispose();
        this.engine = null;
        this.loadedFrom = null;
    }

    void OnProcessExit(object? sender, EventArgs e)
    {
        if (!this.gate.Wait(0))
            return;
        try
        {
            this.Release();
        }
        finally
        {
            this.gate.Release();
        }
    }

    public void Dispose()
    {
        if (this.disposed)
            return;
        AppDomain.CurrentDomain.ProcessExit -= this.OnProcessExit;
        this.Unload();
        this.disposed = true;
        this.idle.Dispose();
        this.gate.Dispose();
    }
}
