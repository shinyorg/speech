using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Whisper.net;
using Whisper.net.LibraryLoader;

namespace Shiny.Speech.Whisper;

/// <summary>
/// Loads Whisper models and keeps them loaded: one <see cref="WhisperFactory"/> per model file per
/// process, shared by live recognition (<see cref="WhisperSpeechToTextProvider"/>) and file
/// transcription (<see cref="IWhisperTranscriber"/>). Registered as a singleton.
/// </summary>
/// <remarks>
/// The model to load is read from <see cref="WhisperConfig"/> on every call, so an app can switch
/// models at runtime by changing <see cref="WhisperConfig.ModelType"/> / <see cref="WhisperConfig.Quantization"/>;
/// the next transcription loads the new model. Models already loaded stay in memory until
/// <see cref="Unload"/> is called.
/// </remarks>
public sealed class WhisperFactoryCache : IDisposable
{
    readonly WhisperConfig config;
    readonly IWhisperModelStore store;
    readonly ILogger logger;
    readonly SemaphoreSlim gate = new(1, 1);
    readonly ConcurrentDictionary<string, WhisperFactory> factories = new(StringComparer.Ordinal);

    public WhisperFactoryCache(WhisperConfig config, IWhisperModelStore store, ILogger<WhisperFactoryCache>? logger = null)
    {
        this.config = config;
        this.store = store;
        this.logger = (ILogger?)logger ?? NullLogger.Instance;

        // ggml's Metal backend asserts (and aborts the process) if a model is still loaded when the
        // native library is finalized at exit, so release models during managed shutdown.
        AppDomain.CurrentDomain.ProcessExit += this.OnProcessExit;
    }

    void OnProcessExit(object? sender, EventArgs e)
    {
        // Never block shutdown behind a running transcription.
        if (!this.gate.Wait(0))
            return;

        try
        {
            this.DisposeFactories();
        }
        finally
        {
            this.gate.Release();
        }
    }

    /// <summary>
    /// The native runtime Whisper.net loaded (<c>Cpu</c>, <c>CpuNoAvx</c>, <c>Cuda</c>, <c>Vulkan</c>,
    /// <c>CoreML</c>, <c>OpenVino</c>), or <c>null</c> before the first model loads.
    /// </summary>
    public static string? LoadedRuntime => RuntimeOptions.LoadedLibrary?.ToString();

    /// <summary>whisper.cpp's description of the loaded backend and CPU features (e.g. <c>METAL = 1 | NEON = 1 ...</c>), once a model is loaded.</summary>
    public string? RuntimeInfo { get; private set; }

    /// <summary>
    /// Downloads (when needed and allowed) and loads the configured model. Call at startup, or after
    /// the user picks a model, so the first transcription doesn't pay for the load.
    /// </summary>
    public Task PrepareAsync(IProgress<WhisperDownloadProgress>? downloadProgress = null, CancellationToken cancellationToken = default)
        => this.GetFactoryAsync(downloadProgress, cancellationToken);

    /// <summary>Returns the loaded factory for the configured model, loading it on first use.</summary>
    public async Task<WhisperFactory> GetFactoryAsync(
        IProgress<WhisperDownloadProgress>? downloadProgress = null,
        CancellationToken cancellationToken = default)
    {
        await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var configured = this.store.ConfiguredModelPath;
            if (this.factories.TryGetValue(configured, out var loaded))
                return loaded;

            var path = await this.store.ResolveAsync(downloadProgress, cancellationToken).ConfigureAwait(false);

            this.logger.LogInformation("Loading whisper model {Path}", path);
            var factory = WhisperFactory.FromPath(path, new WhisperFactoryOptions
            {
                UseGpu = this.config.UseGpu
            });

            try
            {
                this.RuntimeInfo = WhisperFactory.GetRuntimeInfo();
            }
            catch (Exception ex)
            {
                this.logger.LogDebug(ex, "Could not read whisper runtime info");
            }

            this.logger.LogInformation(
                "Whisper model loaded (runtime: {Runtime}, {Info})",
                LoadedRuntime,
                this.RuntimeInfo
            );
            this.factories[configured] = factory;
            return factory;
        }
        finally
        {
            this.gate.Release();
        }
    }

    /// <summary>True when the configured model is already loaded in memory.</summary>
    public bool IsLoaded => this.factories.ContainsKey(this.store.ConfiguredModelPath);

    /// <summary>
    /// Releases every loaded model. Do not call while a transcription is running; the next
    /// transcription loads the configured model again.
    /// </summary>
    public void Unload()
    {
        this.gate.Wait();
        try
        {
            this.DisposeFactories();
        }
        finally
        {
            this.gate.Release();
        }
    }

    void DisposeFactories()
    {
        foreach (var factory in this.factories.Values)
            factory.Dispose();

        this.factories.Clear();
    }

    public void Dispose()
    {
        AppDomain.CurrentDomain.ProcessExit -= this.OnProcessExit;
        this.Unload();
        this.gate.Dispose();
    }
}
