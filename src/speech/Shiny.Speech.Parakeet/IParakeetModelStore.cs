namespace Shiny.Speech.Parakeet;

/// <summary>
/// The models on disk: where each one's folder is, whether it's downloaded, downloading it with progress, and removing
/// it. Registered as a singleton by <c>AddParakeetTranscriber()</c> / <c>AddParakeetSpeechToText()</c>; construct
/// <see cref="ParakeetModelStore"/> directly without DI.
/// </summary>
/// <remarks>
/// An app with its own downloader only needs <see cref="GetModelDirectory"/>: put each of the model's
/// <see cref="ParakeetModelInfo.Files"/> there under its name, and the transcriber picks them up. A model counts as
/// downloaded only when every file is there at the catalog's exact size.
/// </remarks>
public interface IParakeetModelStore
{
    /// <summary>The folder models are kept in (<see cref="ParakeetConfig.ModelDirectory"/> or the per-OS default).</summary>
    string ModelDirectory { get; }

    /// <summary>The folder a model's files are (or would be) in.</summary>
    string GetModelDirectory(ParakeetModelInfo model);

    /// <summary>The folder the configured model loads from: <see cref="ParakeetConfig.ModelPath"/>, or its catalog folder.</summary>
    string ConfiguredModelDirectory { get; }

    /// <summary>What is on disk for a model.</summary>
    ParakeetModelState GetState(ParakeetModelInfo model);

    /// <summary>Every file is there, at its size.</summary>
    bool IsDownloaded(ParakeetModelInfo model);

    /// <summary>The catalog models that are downloaded.</summary>
    IReadOnlyList<ParakeetModelInfo> GetDownloadedModels();

    /// <summary>
    /// Downloads a model's missing files, reporting progress across them all. Each file is written to a temporary
    /// name and moved into place only once its size and SHA-256 check out, so a cancelled or failed download never
    /// leaves a file that looks complete; files already there are kept. Returns the model's folder.
    /// </summary>
    Task<string> DownloadAsync(ParakeetModelInfo model, IProgress<ParakeetDownloadProgress>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>Hashes a downloaded model's files and compares them with the catalog. Reads every file.</summary>
    Task<bool> VerifyAsync(ParakeetModelInfo model, CancellationToken cancellationToken = default);

    /// <summary>Deletes a model's folder. Returns true when there was one.</summary>
    bool Delete(ParakeetModelInfo model);

    /// <summary>
    /// The folder of the configured model, downloading it first when it's missing and
    /// <see cref="ParakeetConfig.AutoDownloadModel"/> is on.
    /// </summary>
    /// <exception cref="FileNotFoundException">The model isn't downloaded and auto-download is off.</exception>
    Task<string> ResolveAsync(IProgress<ParakeetDownloadProgress>? progress = null, CancellationToken cancellationToken = default);
}
