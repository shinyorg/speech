using System.Net;
using System.Security.Cryptography;
using Shiny.Speech.Whisper;
using Whisper.net.Ggml;

namespace Shiny.Speech.Tests.Whisper;

public class WhisperModelStoreTests : IDisposable
{
    readonly string directory = Path.Combine(Path.GetTempPath(), "shiny-whisper-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(this.directory))
            Directory.Delete(this.directory, true);
    }

    WhisperModelStore CreateStore(HttpMessageHandler? handler = null, Action<WhisperConfig>? configure = null)
    {
        var config = new WhisperConfig { ModelDirectory = this.directory, AutoDownloadModel = false };
        configure?.Invoke(config);
        return new WhisperModelStore(config, httpClient: new HttpClient(handler ?? new FakeHandler(_ => throw new InvalidOperationException("No network expected"))));
    }

    /// <summary>Writes a file of the given size with (or without) the ggml header — sparse, so catalog-sized files cost nothing.</summary>
    string PlaceFile(string fileName, long size, bool ggmlHeader = true)
    {
        Directory.CreateDirectory(this.directory);
        var path = Path.Combine(this.directory, fileName);
        using var stream = File.Create(path);
        if (ggmlHeader)
            stream.Write("lmgg"u8);
        stream.SetLength(size);
        return path;
    }

    [Test]
    public async Task DefaultModelDirectory_PerOs()
    {
        var home = Path.Combine("/", "home", "me");
        var local = Path.Combine("C:", "Users", "me", "AppData", "Local");

        await Assert.That(WhisperModelStore.GetDefaultModelDirectory(WhisperModelStore.HostOs.MacOS, home, null, local))
            .IsEqualTo(Path.Combine(home, "Library", "Application Support", "shiny.speech", "whisper"));
        await Assert.That(WhisperModelStore.GetDefaultModelDirectory(WhisperModelStore.HostOs.Windows, home, null, local))
            .IsEqualTo(Path.Combine(local, "shiny.speech", "whisper"));
        await Assert.That(WhisperModelStore.GetDefaultModelDirectory(WhisperModelStore.HostOs.Linux, home, null, local))
            .IsEqualTo(Path.Combine(home, ".local", "share", "shiny.speech", "whisper"));
        await Assert.That(WhisperModelStore.GetDefaultModelDirectory(WhisperModelStore.HostOs.Linux, home, "/data/xdg", local))
            .IsEqualTo(Path.Combine("/data/xdg", "shiny.speech", "whisper"));
        await Assert.That(WhisperModelStore.GetDefaultModelDirectory(WhisperModelStore.HostOs.Other, home, null, local))
            .IsEqualTo(Path.Combine(local, "shiny.speech", "whisper"));
    }

    [Test]
    public async Task DefaultModelDirectory_OnThisMachine()
    {
        var expected = OperatingSystem.IsMacOS()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "shiny.speech", "whisper")
            : null;

        if (expected != null)
            await Assert.That(WhisperModelStore.DefaultModelDirectory).IsEqualTo(expected);
        await Assert.That(WhisperModelStore.DefaultModelDirectory).EndsWith(Path.Combine("shiny.speech", "whisper"));
    }

    [Test]
    public async Task Paths_UseTheConfiguredDirectory()
    {
        var store = this.CreateStore(configure: c => c.ModelType = GgmlType.BaseEn);
        var model = WhisperModels.Find(GgmlType.BaseEn)!;

        await Assert.That(store.ModelDirectory).IsEqualTo(this.directory);
        await Assert.That(store.GetModelPath(model)).IsEqualTo(Path.Combine(this.directory, "ggml-base.en.bin"));
        await Assert.That(store.ConfiguredModelPath).IsEqualTo(Path.Combine(this.directory, "ggml-base.en.bin"));
    }

    [Test]
    public async Task FileState_DetectsMissingPartialAndBogusFiles()
    {
        var store = this.CreateStore();
        var model = WhisperModels.Find(GgmlType.TinyEn)!;

        await Assert.That(store.GetFileState(model)).IsEqualTo(WhisperModelFileState.Missing);

        this.PlaceFile(model.FileName, 1_000_000);
        await Assert.That(store.GetFileState(model)).IsEqualTo(WhisperModelFileState.WrongSize);
        await Assert.That(store.IsDownloaded(model)).IsFalse();

        this.PlaceFile(model.FileName, model.SizeBytes, ggmlHeader: false);
        await Assert.That(store.GetFileState(model)).IsEqualTo(WhisperModelFileState.NotAModel);

        this.PlaceFile(model.FileName, model.SizeBytes);
        await Assert.That(store.GetFileState(model)).IsEqualTo(WhisperModelFileState.Ready);
        await Assert.That(store.IsDownloaded(GgmlType.TinyEn)).IsTrue();
        await Assert.That(store.GetDownloadedModels()).Contains(model);
    }

    [Test]
    public async Task Resolve_UsesAFilePlacedByAnotherDownloader()
    {
        var model = WhisperModels.Find(GgmlType.Tiny, QuantizationType.Q5_1)!;
        var store = this.CreateStore(configure: c =>
        {
            c.ModelType = model.Type;
            c.Quantization = model.Quantization;
        });
        var path = this.PlaceFile(model.FileName, model.SizeBytes);

        await Assert.That(await store.ResolveAsync()).IsEqualTo(path);
    }

    [Test]
    public async Task Resolve_RefusesAPartialFileWithoutCrashing()
    {
        var model = WhisperModels.Find(GgmlType.Tiny)!;
        var store = this.CreateStore(configure: c => c.ModelType = GgmlType.Tiny);
        this.PlaceFile(model.FileName, model.SizeBytes - 1);

        await Assert.That(async () => await store.ResolveAsync()).Throws<FileNotFoundException>();
    }

    [Test]
    public async Task Resolve_ExplicitModelPathWithCustomNameOnlyNeedsTheHeader()
    {
        var path = this.PlaceFile("my-finetuned.bin", 5000);
        var store = this.CreateStore(configure: c => c.ModelPath = path);
        await Assert.That(await store.ResolveAsync()).IsEqualTo(path);

        var bogus = this.PlaceFile("not-a-model.bin", 5000, ggmlHeader: false);
        var store2 = this.CreateStore(configure: c => c.ModelPath = bogus);
        await Assert.That(async () => await store2.ResolveAsync()).Throws<FileNotFoundException>();
    }

    [Test]
    public async Task Download_ReportsProgressAndMovesIntoPlace()
    {
        var payload = Model(600_000);
        var store = this.CreateStore(new FakeHandler(_ => Ok(payload)));
        var progress = new ListProgress<WhisperDownloadProgress>();

        // Q4_0 is not in the catalog, so no size/hash to check against.
        var path = await store.DownloadAsync(GgmlType.Tiny, QuantizationType.Q4_0, progress);

        await Assert.That(path).IsEqualTo(Path.Combine(this.directory, "ggml-tiny-q4_0.bin"));
        await Assert.That(File.ReadAllBytes(path)).IsEquivalentTo(payload);
        await Assert.That(store.IsDownloaded(GgmlType.Tiny, QuantizationType.Q4_0)).IsTrue();
        await Assert.That(progress.Reports.First()).IsEqualTo(new WhisperDownloadProgress(0, payload.Length));
        await Assert.That(progress.Reports.Last()).IsEqualTo(new WhisperDownloadProgress(payload.Length, payload.Length));
        await Assert.That(progress.Reports.Last().Fraction).IsEqualTo(1d);
        await Assert.That(Directory.GetFiles(this.directory, "*.tmp")).IsEmpty();
    }

    [Test]
    public async Task Download_RejectsTheWrongFileForACatalogModel()
    {
        var store = this.CreateStore(new FakeHandler(_ => Ok(Model(1000))));
        await Assert.That(async () => await store.DownloadAsync(GgmlType.Base)).Throws<InvalidDataException>();
        await Assert.That(store.GetFileState(GgmlType.Base)).IsEqualTo(WhisperModelFileState.Missing);
        await Assert.That(Directory.GetFiles(this.directory)).IsEmpty();
    }

    [Test]
    public async Task Download_RejectsAnErrorPage()
    {
        var store = this.CreateStore(new FakeHandler(_ => Ok("<html>rate limited</html>"u8.ToArray())));
        await Assert.That(async () => await store.DownloadAsync(GgmlType.Tiny, QuantizationType.Q4_1)).Throws<InvalidDataException>();
        await Assert.That(Directory.GetFiles(this.directory)).IsEmpty();
    }

    [Test]
    public async Task Download_HonoursCancellation()
    {
        var store = this.CreateStore(new FakeHandler(_ => Ok(Model(1000))));
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.That(async () => await store.DownloadAsync(GgmlType.Tiny, QuantizationType.Q4_0, null, cts.Token)).Throws<OperationCanceledException>();
        await Assert.That(store.IsDownloaded(GgmlType.Tiny, QuantizationType.Q4_0)).IsFalse();
    }

    [Test]
    public async Task Download_UsesTheMirror()
    {
        Uri? requested = null;
        var store = this.CreateStore(
            new FakeHandler(r => { requested = r.RequestUri; return Ok(Model(100)); }),
            c => c.ModelDownloadBaseUri = new Uri("https://mirror.example.com/models/")
        );
        await store.DownloadAsync(GgmlType.Small, QuantizationType.Q4_0);
        await Assert.That(requested!.ToString()).IsEqualTo("https://mirror.example.com/models/ggml-small-q4_0.bin");
    }

    [Test]
    public async Task Delete_RemovesTheModelAndLeftovers()
    {
        var store = this.CreateStore();
        this.PlaceFile("ggml-base.bin", 100);
        this.PlaceFile("ggml-base.bin.1234.tmp", 50);

        await Assert.That(store.Delete(GgmlType.Base)).IsTrue();
        await Assert.That(Directory.GetFiles(this.directory)).IsEmpty();
        await Assert.That(store.Delete(GgmlType.Base)).IsFalse();
    }

    [Test]
    public async Task CopyWithProgress_ReportsBytesAndHashes()
    {
        var payload = RandomNumberGenerator.GetBytes(1_000_000);
        await using var source = new TrickleStream(payload, 7000);
        await using var destination = new MemoryStream();
        var progress = new ListProgress<WhisperDownloadProgress>();

        var (written, sha) = await WhisperModelStore.CopyWithProgressAsync(source, destination, payload.Length, progress, CancellationToken.None);

        await Assert.That(written).IsEqualTo(payload.Length);
        await Assert.That(sha).IsEqualTo(Convert.ToHexStringLower(SHA256.HashData(payload)));
        await Assert.That(progress.Reports.Select(x => x.BytesDownloaded)).IsOrderedBy(x => x);
        await Assert.That(progress.Reports.Count).IsBetween(4, 10);
        await Assert.That(progress.Reports.Last()).IsEqualTo(new WhisperDownloadProgress(payload.Length, payload.Length));
    }

    [Test]
    public async Task CopyWithProgress_UnknownTotalHasNoFraction()
    {
        await using var source = new MemoryStream(new byte[10]);
        var progress = new ListProgress<WhisperDownloadProgress>();
        await WhisperModelStore.CopyWithProgressAsync(source, Stream.Null, null, progress, CancellationToken.None);
        await Assert.That(progress.Reports.Last().Fraction).IsNull();
        await Assert.That(progress.Reports.Last().BytesDownloaded).IsEqualTo(10L);
    }

    static byte[] Model(int size)
    {
        var bytes = RandomNumberGenerator.GetBytes(size);
        "lmgg"u8.CopyTo(bytes);
        return bytes;
    }

    static HttpResponseMessage Ok(byte[] content)
        => new(HttpStatusCode.OK) { Content = new ByteArrayContent(content) };

    sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(respond(request));
        }
    }

    /// <summary>Hands out at most <c>chunk</c> bytes per read, like a network stream.</summary>
    sealed class TrickleStream(byte[] data, int chunk) : MemoryStream(data)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => base.ReadAsync(buffer[..Math.Min(chunk, buffer.Length)], cancellationToken);
    }
}
