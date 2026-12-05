using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SherpaOnnx;

namespace Shiny.Speech.Parakeet;

/// <summary>
/// Loads the configured Parakeet model and keeps it loaded while it's used: one sherpa-onnx recognizer per process,
/// shared by live recognition (<see cref="ParakeetSpeechToTextProvider"/>) and transcription
/// (<see cref="IParakeetTranscriber"/>), and let go after <see cref="ParakeetConfig.UnloadAfter"/> of no use.
/// Registered as a singleton.
/// </summary>
/// <remarks>
/// Decoding is one at a time: the recognizer is used under a lock, which also keeps it from being let go mid-decode.
/// A change of <see cref="ParakeetConfig.Model"/> takes effect at the next use, which loads the new model.
/// </remarks>
public sealed class ParakeetRecognizerCache : IDisposable
{
    readonly ParakeetConfig config;
    readonly IParakeetModelStore store;
    readonly ILogger logger;
    readonly SemaphoreSlim gate = new(1, 1);
    readonly Timer idle;
    OfflineRecognizer? recognizer;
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
    public bool IsLoaded => this.recognizer != null && this.loadedFrom == this.store.ConfiguredModelDirectory;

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

    /// <summary>Runs <paramref name="decode"/> with the loaded recognizer, loading it first if need be. One at a time.</summary>
    public async Task<T> UseAsync<T>(Func<OfflineRecognizer, T> decode, CancellationToken cancellationToken = default)
    {
        await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var recognizer = await this.LoadAsync(null, cancellationToken).ConfigureAwait(false);
            return await Task.Run(() => decode(recognizer), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            this.gate.Release();
            this.ScheduleUnload();
        }
    }

    async Task<OfflineRecognizer> LoadAsync(IProgress<ParakeetDownloadProgress>? progress, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(this.disposed, this);
        var wanted = this.store.ConfiguredModelDirectory;
        if (this.recognizer != null && this.loadedFrom == wanted)
            return this.recognizer;

        this.Release();
        var directory = await this.store.ResolveAsync(progress, cancellationToken).ConfigureAwait(false);

        var settings = new OfflineRecognizerConfig();
        settings.FeatConfig.SampleRate = ParakeetAudio.SampleRate;
        settings.FeatConfig.FeatureDim = 80;
        settings.ModelConfig.Transducer.Encoder = Path.Combine(directory, "encoder.int8.onnx");
        settings.ModelConfig.Transducer.Decoder = Path.Combine(directory, "decoder.int8.onnx");
        settings.ModelConfig.Transducer.Joiner = Path.Combine(directory, "joiner.int8.onnx");
        settings.ModelConfig.Tokens = Path.Combine(directory, "tokens.txt");
        settings.ModelConfig.ModelType = "nemo_transducer";
        settings.ModelConfig.NumThreads = this.config.ThreadCount;
        settings.ModelConfig.Provider = this.config.Provider;
        settings.ModelConfig.Debug = 0;

        this.logger.LogInformation("Loading Parakeet from {Directory} ({Threads} threads, {Provider})", directory, settings.ModelConfig.NumThreads, settings.ModelConfig.Provider);
        var started = DateTime.UtcNow;
        this.recognizer = await Task.Run(() => new OfflineRecognizer(settings), cancellationToken).ConfigureAwait(false);
        this.loadedFrom = wanted;
        this.logger.LogInformation("Parakeet loaded in {Elapsed}", DateTime.UtcNow - started);
        return this.recognizer;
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
            if (this.recognizer != null)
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
        this.recognizer?.Dispose();
        this.recognizer = null;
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
