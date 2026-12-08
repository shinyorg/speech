using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Shiny.Speech.Parakeet;

/// <summary>
/// Default <see cref="IParakeetModelStore"/>: a folder per model, its files downloaded over HTTPS with progress and
/// checked by size and SHA-256. On iOS a downloaded model is kept out of iCloud backup (it can be downloaded again).
/// </summary>
public partial class ParakeetModelStore : IParakeetModelStore
{
    /// <summary>
    /// The files a sherpa-onnx model folder you supply yourself (<see cref="ParakeetConfig.ModelPath"/>) must hold. On
    /// iOS and Mac Catalyst the folder holds a Core ML build instead: see <see cref="ParakeetModelInfo.RequiredEntries"/>.
    /// </summary>
    public static readonly IReadOnlyList<string> RequiredFiles = ["encoder.int8.onnx", "decoder.int8.onnx", "joiner.int8.onnx", "tokens.txt"];

    // Downloads of the same model within this process share one lock; another process racing on the same folder is
    // handled by writing each file to a temporary name and moving it into place.
    static readonly ConcurrentDictionary<string, SemaphoreSlim> DownloadLocks = new(StringComparer.Ordinal);

    static readonly Lazy<HttpClient> SharedClient = new(() => new HttpClient { Timeout = Timeout.InfiniteTimeSpan });

    readonly ParakeetConfig config;
    readonly ILogger logger;
    readonly HttpClient httpClient;

    /// <param name="config">The configuration that picks the model and folder.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="httpClient">Optional client for downloads (proxy, auth). Downloads are bounded by the caller's token, not its timeout.</param>
    public ParakeetModelStore(ParakeetConfig config, ILogger<ParakeetModelStore>? logger = null, HttpClient? httpClient = null)
    {
        this.config = config;
        this.logger = (ILogger?)logger ?? NullLogger.Instance;
        this.httpClient = httpClient ?? SharedClient.Value;
    }

    /// <summary>
    /// The per-OS default folder: <c>~/Library/Application Support/shiny.speech/parakeet</c> on macOS,
    /// <c>%LOCALAPPDATA%\shiny.speech\parakeet</c> on Windows, <c>$XDG_DATA_HOME/shiny.speech/parakeet</c> (falling back
    /// to <c>~/.local/share/...</c>) on Linux, and the app's private data folder on Android, iOS and Mac Catalyst.
    /// </summary>
    public static string DefaultModelDirectory => GetDefaultModelDirectory(
        CurrentHostOs,
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        Environment.GetEnvironmentVariable("XDG_DATA_HOME"),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
    );

    internal enum HostOs { MacOS, Windows, Linux, Other }

    internal static HostOs CurrentHostOs
    {
        get
        {
            if (OperatingSystem.IsMacCatalyst() || OperatingSystem.IsIOS() || OperatingSystem.IsAndroid())
                return HostOs.Other;
            if (OperatingSystem.IsMacOS())
                return HostOs.MacOS;
            if (OperatingSystem.IsWindows())
                return HostOs.Windows;
            return OperatingSystem.IsLinux() ? HostOs.Linux : HostOs.Other;
        }
    }

    internal static string GetDefaultModelDirectory(HostOs os, string home, string? xdgDataHome, string localAppData)
    {
        var root = os switch
        {
            HostOs.MacOS => Path.Combine(home, "Library", "Application Support"),
            HostOs.Linux => String.IsNullOrWhiteSpace(xdgDataHome) ? Path.Combine(home, ".local", "share") : xdgDataHome,
            _ => localAppData
        };
        return Path.Combine(root, "shiny.speech", "parakeet");
    }

    public string ModelDirectory => this.config.ModelDirectory ?? DefaultModelDirectory;

    public string GetModelDirectory(ParakeetModelInfo model) => Path.Combine(this.ModelDirectory, model.FolderName);

    public string ConfiguredModelDirectory => this.config.ModelPath ?? this.GetModelDirectory(ParakeetModels.Get(this.config.Model));

    public ParakeetModelState GetState(ParakeetModelInfo model) => GetState(this.GetModelDirectory(model), model.Files);

    /// <summary>What is in a model folder, against the files it should hold.</summary>
    public static ParakeetModelState GetState(string directory, IReadOnlyList<ParakeetModelFile> files)
    {
        var present = files.Select(f => new FileInfo(Path.Combine(directory, f.Name))).ToList();
        if (present.All(f => !f.Exists))
            return ParakeetModelState.Missing;
        var complete = present.Zip(files).All(p => p.First.Exists && p.First.Length == p.Second.SizeBytes);
        return complete ? ParakeetModelState.Ready : ParakeetModelState.Partial;
    }

    public bool IsDownloaded(ParakeetModelInfo model) => this.GetState(model) == ParakeetModelState.Ready;

    public IReadOnlyList<ParakeetModelInfo> GetDownloadedModels() => ParakeetModels.All.Where(this.IsDownloaded).ToList();

    public async Task<string> DownloadAsync(ParakeetModelInfo model, IProgress<ParakeetDownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var directory = this.GetModelDirectory(model);
        var gate = DownloadLocks.GetOrAdd(Path.GetFullPath(directory), _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(directory);
            var total = model.SizeBytes;
            bool Done(ParakeetModelFile file) => new FileInfo(Path.Combine(directory, file.Name)) is { Exists: true } f && f.Length == file.SizeBytes;
            var done = model.Files.Where(Done).Sum(f => f.SizeBytes);
            progress?.Report(new ParakeetDownloadProgress(done, total, ""));

            foreach (var file in model.Files.Where(f => !Done(f)))
            {
                var before = done;
                // Reported in step, not posted like Progress<T>: a late report must not land after the final one.
                var fileProgress = new InlineProgress<long>(bytes => progress?.Report(new ParakeetDownloadProgress(before + bytes, total, file.Name)));
                await this.DownloadFileAsync(model.GetDownloadUri(file), Path.Combine(directory, file.Name), file, progress == null ? null : fileProgress, cancellationToken).ConfigureAwait(false);
                done += file.SizeBytes;
                progress?.Report(new ParakeetDownloadProgress(done, total, file.Name));
            }

            this.OnDownloaded(directory);
            this.logger.LogInformation("Parakeet model {Model} is in {Directory}", model.DisplayName, directory);
            return directory;
        }
        finally
        {
            gate.Release();
        }
    }

    async Task DownloadFileAsync(Uri uri, string path, ParakeetModelFile file, IProgress<long>? progress, CancellationToken cancellationToken)
    {
        this.logger.LogInformation("Downloading {Uri} to {Path}", uri, path);
        var temp = $"{path}.{Environment.ProcessId}.tmp";
        try
        {
            // A Core ML model's files sit in folders of their own (Encoder.mlmodelc/weights/weight.bin).
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            var token = Environment.GetEnvironmentVariable("HF_TOKEN");
            if (uri.Host.EndsWith("huggingface.co", StringComparison.OrdinalIgnoreCase) && !String.IsNullOrWhiteSpace(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await this.httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            string sha256;
            long written;
            await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
            await using (var destination = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                (written, sha256) = await CopyWithProgressAsync(source, destination, progress, cancellationToken).ConfigureAwait(false);
            }

            if (written != file.SizeBytes)
                throw new InvalidDataException($"Downloaded {written:N0} bytes from {uri}, expected {file.SizeBytes:N0}.");
            if (!String.Equals(sha256, file.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"The file downloaded from {uri} failed its SHA-256 check.");

            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            TryDelete(temp);
            throw;
        }
    }

    /// <summary>Copies a stream, hashing as it goes and reporting bytes at most every 256 KB (and at the end).</summary>
    internal static async Task<(long Written, string Sha256)> CopyWithProgressAsync(Stream source, Stream destination, IProgress<long>? progress, CancellationToken cancellationToken)
    {
        const int ReportEvery = 256 * 1024;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long written = 0;
        long reported = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            hash.AppendData(buffer, 0, read);
            written += read;
            if (written - reported >= ReportEvery)
            {
                reported = written;
                progress?.Report(written);
            }
        }
        if (reported != written)
            progress?.Report(written);
        return (written, Convert.ToHexStringLower(hash.GetHashAndReset()));
    }

    public async Task<bool> VerifyAsync(ParakeetModelInfo model, CancellationToken cancellationToken = default)
    {
        if (!this.IsDownloaded(model))
            return false;
        var directory = this.GetModelDirectory(model);
        foreach (var file in model.Files)
        {
            await using var stream = File.OpenRead(Path.Combine(directory, file.Name));
            var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
            if (!String.Equals(Convert.ToHexStringLower(hash), file.Sha256, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }

    public bool Delete(ParakeetModelInfo model)
    {
        var directory = this.GetModelDirectory(model);
        if (!Directory.Exists(directory))
            return false;
        Directory.Delete(directory, recursive: true);
        return true;
    }

    public async Task<string> ResolveAsync(IProgress<ParakeetDownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        if (this.config.ModelPath is { } own)
        {
            var missing = ParakeetModels.Get(this.config.Model).RequiredEntries.Where(f => !Path.Exists(Path.Combine(own, f))).ToList();
            if (missing.Count > 0)
                throw new FileNotFoundException($"The Parakeet model folder '{own}' is missing {String.Join(", ", missing)}.", own);
            return own;
        }

        var model = ParakeetModels.Get(this.config.Model);
        var state = this.GetState(model);
        if (state == ParakeetModelState.Ready)
            return this.GetModelDirectory(model);

        if (!this.config.AutoDownloadModel)
        {
            var directory = this.GetModelDirectory(model);
            throw new FileNotFoundException(
                $"The Parakeet model '{model.DisplayName}' is not downloaded ({state}) and {nameof(ParakeetConfig.AutoDownloadModel)} is off. " +
                "Download it first (IParakeetModelStore.DownloadAsync) or turn auto-download on.",
                directory
            );
        }
        return await this.DownloadAsync(model, progress, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>A model finished downloading into its folder (iOS: keeps it out of iCloud backup).</summary>
    partial void OnDownloaded(string directory);

    static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch
        {
            // best effort
        }
    }
}

/// <summary>An <see cref="IProgress{T}"/> that runs its handler on the reporting thread, in order.</summary>
sealed class InlineProgress<T>(Action<T> handler) : IProgress<T>
{
    public void Report(T value) => handler(value);
}
