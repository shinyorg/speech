using System.Net;
using System.Security.Cryptography;
using Shiny.Speech.Parakeet;
using Shiny.Speech.Tests.Whisper;

namespace Shiny.Speech.Tests.Parakeet;

public class ParakeetModelStoreTests
{
    static string TempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "shiny-parakeet-tests", Guid.NewGuid().ToString("n"));
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>A small made-up model whose files the fake server serves.</summary>
    static (ParakeetModelInfo Model, Dictionary<string, byte[]> Content) TinyModel()
    {
        var content = ParakeetModelStore.RequiredFiles.ToDictionary(name => name, name => Enumerable.Range(0, 1000 + name.Length).Select(i => (byte)(i * 7 + name.Length)).ToArray());
        var files = content.Select(kv => new ParakeetModelFile(kv.Key, kv.Value.Length, Convert.ToHexStringLower(SHA256.HashData(kv.Value)))).ToList();
        var model = ParakeetModels.TdtV3 with { FolderName = "tiny", BaseUri = new Uri("https://example.test/m/"), Files = files };
        return (model, content);
    }

    sealed class FakeServer(Dictionary<string, byte[]> content) : HttpMessageHandler
    {
        public List<string> Requested { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var name = request.RequestUri!.Segments[^1];
            this.Requested.Add(name);
            var response = content.TryGetValue(name, out var bytes)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) }
                : new HttpResponseMessage(HttpStatusCode.NotFound);
            return Task.FromResult(response);
        }
    }

    [Test]
    public async Task DefaultDirectories()
    {
        await Assert.That(ParakeetModelStore.GetDefaultModelDirectory(ParakeetModelStore.HostOs.MacOS, "/Users/a", null, "/x")).IsEqualTo("/Users/a/Library/Application Support/shiny.speech/parakeet");
        await Assert.That(ParakeetModelStore.GetDefaultModelDirectory(ParakeetModelStore.HostOs.Linux, "/home/a", null, "/x")).IsEqualTo("/home/a/.local/share/shiny.speech/parakeet");
        await Assert.That(ParakeetModelStore.GetDefaultModelDirectory(ParakeetModelStore.HostOs.Linux, "/home/a", "/data", "/x")).IsEqualTo("/data/shiny.speech/parakeet");
    }

    [Test]
    public async Task StateFollowsTheFilesOnDisk()
    {
        var (model, content) = TinyModel();
        var store = new ParakeetModelStore(new ParakeetConfig { ModelDirectory = TempDirectory() });
        await Assert.That(store.GetState(model)).IsEqualTo(ParakeetModelState.Missing);

        var folder = store.GetModelDirectory(model);
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "tokens.txt"), content["tokens.txt"]);
        await Assert.That(store.GetState(model)).IsEqualTo(ParakeetModelState.Partial);

        foreach (var (name, bytes) in content)
            File.WriteAllBytes(Path.Combine(folder, name), bytes);
        await Assert.That(store.GetState(model)).IsEqualTo(ParakeetModelState.Ready);

        File.WriteAllBytes(Path.Combine(folder, "joiner.int8.onnx"), [1, 2, 3]);
        await Assert.That(store.GetState(model)).IsEqualTo(ParakeetModelState.Partial);
    }

    [Test]
    public async Task DownloadsOnlyWhatIsMissingAndReportsProgressAcrossFiles()
    {
        var (model, content) = TinyModel();
        var server = new FakeServer(content);
        var store = new ParakeetModelStore(new ParakeetConfig { ModelDirectory = TempDirectory() }, null, new HttpClient(server));
        var folder = store.GetModelDirectory(model);
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "tokens.txt"), content["tokens.txt"]);

        var progress = new ListProgress<ParakeetDownloadProgress>();
        await store.DownloadAsync(model, progress);

        await Assert.That(store.IsDownloaded(model)).IsTrue();
        await Assert.That(await store.VerifyAsync(model)).IsTrue();
        await Assert.That(server.Requested).DoesNotContain("tokens.txt");
        await Assert.That(server.Requested.Count).IsEqualTo(3);
        await Assert.That(progress.Reports.First().BytesDownloaded).IsEqualTo(content["tokens.txt"].Length);
        await Assert.That(progress.Reports.Last().Fraction).IsEqualTo(1d);
        await Assert.That(Directory.EnumerateFiles(folder, "*.tmp")).IsEmpty();
    }

    [Test]
    public async Task AFileThatFailsItsHashIsNotKept()
    {
        var (model, content) = TinyModel();
        var corrupt = content.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray());
        corrupt["decoder.int8.onnx"][10] ^= 0xFF;
        var store = new ParakeetModelStore(new ParakeetConfig { ModelDirectory = TempDirectory() }, null, new HttpClient(new FakeServer(corrupt)));

        await Assert.That(async () => await store.DownloadAsync(model)).Throws<InvalidDataException>();
        var folder = store.GetModelDirectory(model);
        await Assert.That(File.Exists(Path.Combine(folder, "decoder.int8.onnx"))).IsFalse();
        await Assert.That(Directory.EnumerateFiles(folder, "*.tmp")).IsEmpty();
        await Assert.That(store.GetState(model)).IsNotEqualTo(ParakeetModelState.Ready);
    }

    [Test]
    public async Task ResolveThrowsWhenMissingAndAutoDownloadIsOff()
    {
        var store = new ParakeetModelStore(new ParakeetConfig { ModelDirectory = TempDirectory(), AutoDownloadModel = false });
        await Assert.That(async () => await store.ResolveAsync()).Throws<FileNotFoundException>();
    }

    [Test]
    public async Task AnOwnModelFolderMustHoldEveryFile()
    {
        var folder = TempDirectory();
        File.WriteAllText(Path.Combine(folder, "tokens.txt"), "a 0");
        var store = new ParakeetModelStore(new ParakeetConfig { ModelPath = folder });
        await Assert.That(async () => await store.ResolveAsync()).Throws<FileNotFoundException>();
        await Assert.That(store.ConfiguredModelDirectory).IsEqualTo(folder);
    }

    [Test]
    public async Task DeleteRemovesTheFolder()
    {
        var (model, content) = TinyModel();
        var store = new ParakeetModelStore(new ParakeetConfig { ModelDirectory = TempDirectory() }, null, new HttpClient(new FakeServer(content)));
        await store.DownloadAsync(model);
        await Assert.That(store.Delete(model)).IsTrue();
        await Assert.That(store.GetState(model)).IsEqualTo(ParakeetModelState.Missing);
        await Assert.That(store.Delete(model)).IsFalse();
    }
}
