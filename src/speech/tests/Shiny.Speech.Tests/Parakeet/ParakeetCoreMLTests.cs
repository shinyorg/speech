using System.Net;
using System.Security.Cryptography;
using Shiny.Speech.Parakeet;

namespace Shiny.Speech.Tests.Parakeet;

/// <summary>
/// The Core ML catalog (iOS and Mac Catalyst) and what the store does with a model whose files sit in folders. These run
/// on the base build, where Core ML models are listed but not supported.
/// </summary>
public class ParakeetCoreMLTests
{
    static readonly ParakeetModelInfo[] CoreMLModels =
    [
        ParakeetCoreMLCatalog.TdtV3,
        ParakeetCoreMLCatalog.TdtV2English,
        ParakeetCoreMLCatalog.Ultra,
        ParakeetCoreMLCatalog.Redux,
        ParakeetCoreMLCatalog.Phonon2English
    ];

    [Test]
    public async Task EveryCoreMLModelHasItsBundlesAndVocabularyWithHashes()
    {
        foreach (var model in CoreMLModels)
        {
            await Assert.That(model.Runtime).IsEqualTo(ParakeetRuntime.CoreML);
            var joint = model.Model == ParakeetModel.TdtV2English ? "JointDecision.mlmodelc" : "JointDecisionv3.mlmodelc";
            await Assert.That(model.RequiredEntries).IsEquivalentTo(new[] { "Decoder.mlmodelc", "Encoder.mlmodelc", joint, "parakeet_vocab.json", "Preprocessor.mlmodelc" });
            await Assert.That(model.Files.Select(f => f.Name).Distinct().Count()).IsEqualTo(model.Files.Count);
            foreach (var file in model.Files)
            {
                await Assert.That(file.Sha256).Matches("^[0-9a-f]{64}$");
                await Assert.That(file.SizeBytes).IsGreaterThan(0);
            }
            // Pinned to a revision, so the hashes can't drift under it.
            await Assert.That(model.BaseUri.ToString()).Matches("^https://huggingface\\.co/FluidInference/[^/]+/resolve/[0-9a-f]{40}/$");
            await Assert.That(model.MinimumIosVersion).IsBetween(17, 18);
        }
    }

    [Test]
    public async Task NativeIdsMatchTheWrapper()
    {
        // In step with modelVersion() in native/ShinyParakeetNative.
        await Assert.That(CoreMLModels.Select(m => m.NativeId)).IsEquivalentTo(new[] { 0, 1, 2, 3, 4 });
        await Assert.That(ParakeetModels.SherpaTdtV3.NativeId).IsEqualTo(-1);
    }

    [Test]
    public async Task SizesAndLanguages()
    {
        await Assert.That(ParakeetCoreMLCatalog.Redux.SizeBytes).IsBetween(200_000_000L, 240_000_000L);
        await Assert.That(ParakeetCoreMLCatalog.Ultra.SizeBytes).IsBetween(600_000_000L, 660_000_000L);
        await Assert.That(ParakeetCoreMLCatalog.Ultra.Languages.Count).IsEqualTo(25);
        await Assert.That(ParakeetCoreMLCatalog.Phonon2English.IsEnglishOnly).IsTrue();
        await Assert.That(ParakeetCoreMLCatalog.Redux.MinimumIosVersion).IsEqualTo(18);
        await Assert.That(ParakeetCoreMLCatalog.Ultra.MinimumIosVersion).IsEqualTo(17);
    }

    [Test]
    public async Task ThisPlatformListsOnlySherpaModels()
    {
        await Assert.That(ParakeetModels.All).IsEquivalentTo(new[] { ParakeetModels.SherpaTdtV3, ParakeetModels.SherpaTdtV2English });
        await Assert.That(ParakeetModels.TdtV3.Runtime).IsEqualTo(ParakeetRuntime.SherpaOnnx);
        await Assert.That(ParakeetModels.Ultra.IsSupported).IsFalse();
        await Assert.That(ParakeetModels.TdtV3.IsSupported).IsTrue();
        await Assert.That(() => ParakeetModels.Get(ParakeetModel.Ultra)).Throws<PlatformNotSupportedException>();
        await Assert.That(ParakeetModels.Get(ParakeetModel.TdtV2English)).IsEqualTo(ParakeetModels.SherpaTdtV2English);
    }

    [Test]
    public async Task DownloadsFilesIntoTheirFolders()
    {
        var content = new Dictionary<string, byte[]>
        {
            ["Encoder.mlmodelc/weights/weight.bin"] = Bytes(4000, 3),
            ["Encoder.mlmodelc/model.mil"] = Bytes(700, 5),
            ["parakeet_vocab.json"] = Bytes(300, 7)
        };
        var files = content.Select(kv => new ParakeetModelFile(kv.Key, kv.Value.Length, Convert.ToHexStringLower(SHA256.HashData(kv.Value)))).ToList();
        var model = ParakeetCoreMLCatalog.TdtV3 with { FolderName = "tiny-coreml", BaseUri = new Uri("https://example.test/m/"), Files = files };
        var directory = Path.Combine(Path.GetTempPath(), "shiny-parakeet-tests", Guid.NewGuid().ToString("n"));
        var server = new PathServer(content);
        var store = new ParakeetModelStore(new ParakeetConfig { ModelDirectory = directory }, null, new HttpClient(server));

        await Assert.That(store.GetState(model)).IsEqualTo(ParakeetModelState.Missing);
        var folder = await store.DownloadAsync(model);

        await Assert.That(File.ReadAllBytes(Path.Combine(folder, "Encoder.mlmodelc", "weights", "weight.bin"))).IsEquivalentTo(content["Encoder.mlmodelc/weights/weight.bin"]);
        await Assert.That(store.GetState(model)).IsEqualTo(ParakeetModelState.Ready);
        await Assert.That(await store.VerifyAsync(model)).IsTrue();
        await Assert.That(server.Requested).Contains("Encoder.mlmodelc/weights/weight.bin");
        await Assert.That(Directory.EnumerateFiles(folder, "*.tmp", SearchOption.AllDirectories)).IsEmpty();

        // A bundle that lost a file is a partial download again.
        File.Delete(Path.Combine(folder, "Encoder.mlmodelc", "model.mil"));
        await Assert.That(store.GetState(model)).IsEqualTo(ParakeetModelState.Partial);
    }

    static byte[] Bytes(int count, int seed) => Enumerable.Range(0, count).Select(i => (byte)(i * seed + 1)).ToArray();

    /// <summary>Serves files by their path under <c>/m/</c>.</summary>
    sealed class PathServer(Dictionary<string, byte[]> content) : HttpMessageHandler
    {
        public List<string> Requested { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = Uri.UnescapeDataString(request.RequestUri!.AbsolutePath["/m/".Length..]);
            this.Requested.Add(path);
            var response = content.TryGetValue(path, out var bytes)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) }
                : new HttpResponseMessage(HttpStatusCode.NotFound);
            return Task.FromResult(response);
        }
    }
}
