using Whisper.net.Ggml;

namespace Shiny.Speech.Whisper;

/// <summary>
/// The on-disk model cache: where each model lives, whether it is downloaded, downloading it with
/// progress, and removing it. Registered as a singleton by <c>AddWhisperTranscriber()</c> /
/// <c>AddWhisperSpeechToText()</c>; construct <see cref="WhisperModelStore"/> directly without DI.
/// </summary>
/// <remarks>
/// Apps that bring their own downloader only need <see cref="GetModelPath(WhisperModelInfo)"/>: download
/// <see cref="WhisperModelInfo.DownloadUri"/> to that path and the provider and transcriber pick it up.
/// A file is only treated as downloaded when it has the catalog's exact size and starts with the
/// ggml header, so a partial download is reported as not downloaded instead of reaching native code.
/// </remarks>
public interface IWhisperModelStore
{
    /// <summary>The directory models are cached in (<see cref="WhisperConfig.ModelDirectory"/> or the per-OS default).</summary>
    string ModelDirectory { get; }

    /// <summary>The path a model is (or would be) cached at — <see cref="ModelDirectory"/> plus <see cref="WhisperModelInfo.FileName"/>.</summary>
    string GetModelPath(GgmlType type, QuantizationType quantization = QuantizationType.NoQuantization);

    /// <inheritdoc cref="GetModelPath(GgmlType, QuantizationType)"/>
    string GetModelPath(WhisperModelInfo model);

    /// <summary>The path the configured model loads from: <see cref="WhisperConfig.ModelPath"/>, or its cache path.</summary>
    string ConfiguredModelPath { get; }

    /// <summary>What is on disk for a model: missing, partial, not a model, or ready.</summary>
    WhisperModelFileState GetFileState(GgmlType type, QuantizationType quantization = QuantizationType.NoQuantization);

    /// <inheritdoc cref="GetFileState(GgmlType, QuantizationType)"/>
    WhisperModelFileState GetFileState(WhisperModelInfo model);

    /// <summary>True when the model is on disk, complete and loadable (<see cref="WhisperModelFileState.Ready"/>).</summary>
    bool IsDownloaded(GgmlType type, QuantizationType quantization = QuantizationType.NoQuantization);

    /// <inheritdoc cref="IsDownloaded(GgmlType, QuantizationType)"/>
    bool IsDownloaded(WhisperModelInfo model);

    /// <summary>The catalog models that are downloaded and ready in <see cref="ModelDirectory"/>.</summary>
    IReadOnlyList<WhisperModelInfo> GetDownloadedModels();

    /// <summary>
    /// Downloads a model into the cache, reporting bytes as they arrive. The file is written to a
    /// temporary name and moved into place only after its size (and SHA-256, for catalog models)
    /// check out, so a cancelled or failed download never leaves a file that looks complete. Returns
    /// the model's path. Already-downloaded models return immediately.
    /// </summary>
    Task<string> DownloadAsync(
        GgmlType type,
        QuantizationType quantization = QuantizationType.NoQuantization,
        IProgress<WhisperDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default
    );

    /// <inheritdoc cref="DownloadAsync(GgmlType, QuantizationType, IProgress{WhisperDownloadProgress}?, CancellationToken)"/>
    Task<string> DownloadAsync(
        WhisperModelInfo model,
        IProgress<WhisperDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>Hashes a downloaded catalog model and compares it with <see cref="WhisperModelInfo.Sha256"/>. Reads the whole file.</summary>
    Task<bool> VerifyAsync(WhisperModelInfo model, CancellationToken cancellationToken = default);

    /// <summary>Deletes a cached model (and any leftover temporary files for it). Returns true when a file was removed.</summary>
    bool Delete(GgmlType type, QuantizationType quantization = QuantizationType.NoQuantization);

    /// <inheritdoc cref="Delete(GgmlType, QuantizationType)"/>
    bool Delete(WhisperModelInfo model);

    /// <summary>
    /// Returns the path of the configured model (<see cref="WhisperConfig"/>), downloading it first
    /// when it is missing or incomplete and <see cref="WhisperConfig.AutoDownloadModel"/> is on.
    /// </summary>
    /// <exception cref="FileNotFoundException">The model is not downloaded and auto-download is off.</exception>
    Task<string> ResolveAsync(IProgress<WhisperDownloadProgress>? progress = null, CancellationToken cancellationToken = default);
}
