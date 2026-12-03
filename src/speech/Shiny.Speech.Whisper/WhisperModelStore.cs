using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Whisper.net.Ggml;

namespace Shiny.Speech.Whisper;

/// <summary>
/// Default <see cref="IWhisperModelStore"/>: a directory of ggml files named the whisper.cpp way,
/// downloaded over HTTPS with progress and validated by size, header and SHA-256.
/// </summary>
public class WhisperModelStore : IWhisperModelStore
{
    // whisper.cpp writes the magic 0x67676d6c ("ggml") as a little-endian uint32.
    static ReadOnlySpan<byte> GgmlMagic => "lmgg"u8;

    // Downloads of the same file within this process share one lock; a second process racing on the
    // same cache is handled by the temp-file-then-move below.
    static readonly ConcurrentDictionary<string, SemaphoreSlim> DownloadLocks = new(StringComparer.Ordinal);

    static readonly Lazy<HttpClient> SharedClient = new(() => new HttpClient
    {
        // Large models over a slow link take a while; cancellation is the caller's token.
        Timeout = Timeout.InfiniteTimeSpan
    });

    readonly WhisperConfig config;
    readonly ILogger logger;
    readonly HttpClient httpClient;

    /// <param name="config">The configuration that selects the model and cache directory.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="httpClient">Optional client for downloads (proxy, auth). Its <c>Timeout</c> should be generous; downloads are bounded by the caller's cancellation token.</param>
    public WhisperModelStore(WhisperConfig config, ILogger<WhisperModelStore>? logger = null, HttpClient? httpClient = null)
    {
        this.config = config;
        this.logger = (ILogger?)logger ?? NullLogger.Instance;
        this.httpClient = httpClient ?? SharedClient.Value;
    }

    /// <summary>
    /// The per-OS default cache directory:
    /// <list type="bullet">
    /// <item><description>macOS — <c>~/Library/Application Support/shiny.speech/whisper</c> (inside the app container when sandboxed)</description></item>
    /// <item><description>Windows — <c>%LOCALAPPDATA%\shiny.speech\whisper</c></description></item>
    /// <item><description>Linux — <c>$XDG_DATA_HOME/shiny.speech/whisper</c>, falling back to <c>~/.local/share/shiny.speech/whisper</c></description></item>
    /// <item><description>iOS, Mac Catalyst, Android — the app's private local data folder</description></item>
    /// </list>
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
            // Mac Catalyst reports IsMacOS() too, but belongs with the sandboxed mobile platforms.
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
            HostOs.Linux => String.IsNullOrWhiteSpace(xdgDataHome)
                ? Path.Combine(home, ".local", "share")
                : xdgDataHome,
            _ => localAppData
        };
        return Path.Combine(root, "shiny.speech", "whisper");
    }

    public string ModelDirectory => this.config.ModelDirectory ?? DefaultModelDirectory;

    public string GetModelPath(GgmlType type, QuantizationType quantization = QuantizationType.NoQuantization)
        => Path.Combine(this.ModelDirectory, WhisperModels.GetFileName(type, quantization));

    public string GetModelPath(WhisperModelInfo model)
        => Path.Combine(this.ModelDirectory, model.FileName);

    public string ConfiguredModelPath => this.config.ModelPath ?? this.GetModelPath(this.config.ModelType, this.config.Quantization);

    public WhisperModelFileState GetFileState(GgmlType type, QuantizationType quantization = QuantizationType.NoQuantization)
        => GetFileState(this.GetModelPath(type, quantization), WhisperModels.Find(type, quantization)?.SizeBytes);

    public WhisperModelFileState GetFileState(WhisperModelInfo model)
        => GetFileState(this.GetModelPath(model), model.SizeBytes);

    public bool IsDownloaded(GgmlType type, QuantizationType quantization = QuantizationType.NoQuantization)
        => this.GetFileState(type, quantization) == WhisperModelFileState.Ready;

    public bool IsDownloaded(WhisperModelInfo model)
        => this.GetFileState(model) == WhisperModelFileState.Ready;

    public IReadOnlyList<WhisperModelInfo> GetDownloadedModels()
        => WhisperModels.All.Where(this.IsDownloaded).ToList();

    /// <summary>
    /// Checks a model file without loading it: it must exist, match <paramref name="expectedSize"/>
    /// when one is known, and start with the ggml header.
    /// </summary>
    /// <param name="path">The model file.</param>
    /// <param name="expectedSize">The exact size from the catalog, or <c>null</c> for a model the catalog does not know.</param>
    public static WhisperModelFileState GetFileState(string path, long? expectedSize)
    {
        var file = new FileInfo(path);
        if (!file.Exists)
            return WhisperModelFileState.Missing;

        var sizeMatches = expectedSize == null
            ? file.Length > GgmlMagic.Length
            : file.Length == expectedSize.Value;
        if (!sizeMatches)
            return WhisperModelFileState.WrongSize;

        return HasGgmlHeader(path) ? WhisperModelFileState.Ready : WhisperModelFileState.NotAModel;
    }

    static bool HasGgmlHeader(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            Span<byte> header = stackalloc byte[4];
            return stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) == header.Length
                && header.SequenceEqual(GgmlMagic);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    public Task<string> DownloadAsync(
        GgmlType type,
        QuantizationType quantization = QuantizationType.NoQuantization,
        IProgress<WhisperDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var entry = WhisperModels.Find(type, quantization);
        var uri = WhisperModels.GetDownloadUri(type, quantization, this.config.ModelDownloadBaseUri);
        return this.DownloadToAsync(
            uri,
            this.GetModelPath(type, quantization),
            entry?.SizeBytes,
            entry?.Sha256,
            progress,
            cancellationToken
        );
    }

    public Task<string> DownloadAsync(
        WhisperModelInfo model,
        IProgress<WhisperDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var uri = this.config.ModelDownloadBaseUri == null
            ? model.DownloadUri
            : WhisperModels.GetDownloadUri(model.Type, model.Quantization, this.config.ModelDownloadBaseUri);

        return this.DownloadToAsync(uri, this.GetModelPath(model), model.SizeBytes, model.Sha256, progress, cancellationToken);
    }

    public async Task<bool> VerifyAsync(WhisperModelInfo model, CancellationToken cancellationToken = default)
    {
        var path = this.GetModelPath(model);
        if (this.GetFileState(model) != WhisperModelFileState.Ready)
            return false;

        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return String.Equals(Convert.ToHexStringLower(hash), model.Sha256, StringComparison.OrdinalIgnoreCase);
    }

    public bool Delete(GgmlType type, QuantizationType quantization = QuantizationType.NoQuantization)
        => DeleteFile(this.GetModelPath(type, quantization));

    public bool Delete(WhisperModelInfo model)
        => DeleteFile(this.GetModelPath(model));

    static bool DeleteFile(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (!String.IsNullOrEmpty(directory) && Directory.Exists(directory))
        {
            var leftovers = Directory.EnumerateFiles(directory, Path.GetFileName(path) + ".*.tmp");
            foreach (var temp in leftovers)
                TryDelete(temp);
        }

        if (!File.Exists(path))
            return false;

        File.Delete(path);
        return true;
    }

    public async Task<string> ResolveAsync(
        IProgress<WhisperDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var path = this.ConfiguredModelPath;
        var entry = WhisperModels.Find(this.config);

        // An explicit ModelPath named after the configured catalog model is held to the catalog's size;
        // any other file name is the app's own model (fine-tuned, converted) and only needs the header.
        var expectedSize = String.Equals(Path.GetFileName(path), entry?.FileName, StringComparison.OrdinalIgnoreCase)
            ? entry?.SizeBytes
            : null;

        var state = GetFileState(path, expectedSize);
        if (state == WhisperModelFileState.Ready)
            return path;

        if (!this.config.AutoDownloadModel)
        {
            throw new FileNotFoundException(
                $"Whisper model '{path}' is not ready ({state}) and {nameof(WhisperConfig.AutoDownloadModel)} is disabled. " +
                "Download it first (IWhisperModelStore.DownloadAsync, or your own downloader to this path) or enable auto-download.",
                path
            );
        }

        if (state != WhisperModelFileState.Missing)
            this.logger.LogWarning("Whisper model {Path} is {State}; downloading it again", path, state);

        var uri = WhisperModels.GetDownloadUri(this.config.ModelType, this.config.Quantization, this.config.ModelDownloadBaseUri);
        return await this
            .DownloadToAsync(uri, path, expectedSize, entry?.Sha256, progress, cancellationToken)
            .ConfigureAwait(false);
    }

    async Task<string> DownloadToAsync(
        Uri uri,
        string path,
        long? expectedSize,
        string? expectedSha256,
        IProgress<WhisperDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        var gate = DownloadLocks.GetOrAdd(Path.GetFullPath(path), _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Another caller may have finished the same download while we waited.
            if (GetFileState(path, expectedSize) == WhisperModelFileState.Ready)
            {
                var length = new FileInfo(path).Length;
                progress?.Report(new WhisperDownloadProgress(length, length));
                return path;
            }

            var directory = Path.GetDirectoryName(path);
            if (!String.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            this.logger.LogInformation("Downloading whisper model {Uri} to {Path}", uri, path);

            // Write to a temp file and move it into place so a killed process (or a second process
            // racing on the same cache) can never leave a truncated model that later fails to load
            // with an opaque native error.
            var temp = $"{path}.{Environment.ProcessId}.tmp";
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                var token = Environment.GetEnvironmentVariable("HF_TOKEN");
                var isHuggingFace = uri.Host.EndsWith("huggingface.co", StringComparison.OrdinalIgnoreCase);
                if (isHuggingFace && !String.IsNullOrWhiteSpace(token))
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                using var response = await this.httpClient
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                    .ConfigureAwait(false);
                response.EnsureSuccessStatusCode();

                var total = response.Content.Headers.ContentLength ?? expectedSize;
                string sha256;
                long written;

                await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
                await using (var destination = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                {
                    (written, sha256) = await CopyWithProgressAsync(source, destination, total, progress, cancellationToken).ConfigureAwait(false);
                }

                if (expectedSize != null && written != expectedSize.Value)
                    throw new InvalidDataException($"Downloaded {written:N0} bytes from {uri}, expected {expectedSize.Value:N0}.");

                if (expectedSha256 != null && !String.Equals(sha256, expectedSha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"The file downloaded from {uri} failed its SHA-256 check.");

                if (!HasGgmlHeader(temp))
                    throw new InvalidDataException($"The file downloaded from {uri} is not a ggml Whisper model.");

                File.Move(temp, path, overwrite: true);
            }
            catch
            {
                TryDelete(temp);
                throw;
            }

            this.logger.LogInformation("Whisper model downloaded to {Path}", path);
            return path;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Copies <paramref name="source"/> to <paramref name="destination"/>, hashing as it goes and
    /// reporting progress at most every 256 KB (and once at the end). Returns bytes written and the
    /// lower-case hex SHA-256.
    /// </summary>
    internal static async Task<(long Written, string Sha256)> CopyWithProgressAsync(
        Stream source,
        Stream destination,
        long? totalBytes,
        IProgress<WhisperDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        const int ReportEvery = 256 * 1024;

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long written = 0;
        long lastReported = 0;

        progress?.Report(new WhisperDownloadProgress(0, totalBytes));

        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            hash.AppendData(buffer, 0, read);
            written += read;

            if (written - lastReported >= ReportEvery)
            {
                lastReported = written;
                progress?.Report(new WhisperDownloadProgress(written, totalBytes));
            }
        }

        if (lastReported != written)
            progress?.Report(new WhisperDownloadProgress(written, totalBytes));

        return (written, Convert.ToHexStringLower(hash.GetHashAndReset()));
    }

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
