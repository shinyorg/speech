using System.Runtime.InteropServices;
using Shiny.Speech.Whisper;
using Whisper.net.Ggml;

namespace Shiny.Speech.Tests.Whisper;

public class WhisperModelsTests
{
    [Test]
    public async Task Catalog_FileNamesAreUnique()
        => await Assert.That(WhisperModels.All.Select(x => x.FileName).Distinct().Count())
            .IsEqualTo(WhisperModels.All.Count);

    [Test]
    public async Task Catalog_EntriesAreComplete()
    {
        foreach (var model in WhisperModels.All)
        {
            await Assert.That(model.SizeBytes).IsGreaterThan(10_000_000L);
            await Assert.That(model.Sha256).Matches("^[0-9a-f]{64}$");
            await Assert.That(model.DownloadUri.ToString()).IsEqualTo(WhisperModels.WhisperCppRepository + model.FileName);
            await Assert.That(model.FileName).IsEqualTo(WhisperModels.GetFileName(model.Type, model.Quantization));
            await Assert.That(model.Speed).IsBetween(1, 5);
            await Assert.That(model.Accuracy).IsBetween(1, 5);
            await Assert.That(model.GoodFor).IsNotEmpty();
            await Assert.That(model.IsEnglishOnly).IsEqualTo(model.FileName.Contains(".en"));
        }
    }

    [Test]
    [Arguments(GgmlType.Base, QuantizationType.NoQuantization, "ggml-base.bin")]
    [Arguments(GgmlType.BaseEn, QuantizationType.NoQuantization, "ggml-base.en.bin")]
    [Arguments(GgmlType.TinyEn, QuantizationType.Q5_1, "ggml-tiny.en-q5_1.bin")]
    [Arguments(GgmlType.LargeV3Turbo, QuantizationType.Q8_0, "ggml-large-v3-turbo-q8_0.bin")]
    public async Task GetFileName_UsesWhisperCppNaming(GgmlType type, QuantizationType quantization, string expected)
        => await Assert.That(WhisperModels.GetFileName(type, quantization)).IsEqualTo(expected);

    [Test]
    public async Task Find_ByTypeAndFileName()
    {
        var model = WhisperModels.Find(GgmlType.BaseEn)!;
        await Assert.That(model.SizeBytes).IsEqualTo(147964211L);
        await Assert.That(model.SizeDisplay).IsEqualTo("148 MB");
        await Assert.That(WhisperModels.FindByFileName("GGML-BASE.EN.BIN")).IsEqualTo(model);
        await Assert.That(WhisperModels.Find(GgmlType.Base, QuantizationType.Q4_0)).IsNull();
    }

    [Test]
    public async Task GetDownloadUri_FallsBackToWhisperNetRepository()
    {
        await Assert.That(WhisperModels.GetDownloadUri(GgmlType.Tiny, QuantizationType.Q4_0).ToString())
            .IsEqualTo("https://huggingface.co/sandrohanea/whisper.net/resolve/v4/q4_0/ggml-tiny.bin");
        await Assert.That(WhisperModels.GetDownloadUri(GgmlType.LargeV2).ToString())
            .IsEqualTo("https://huggingface.co/sandrohanea/whisper.net/resolve/v4/classic/ggml-large-v2.bin");
    }

    [Test]
    public async Task GetDownloadUri_HonoursMirror()
        => await Assert.That(WhisperModels.GetDownloadUri(GgmlType.Base, QuantizationType.Q5_1, new Uri("https://models.example.com/whisper")).ToString())
            .IsEqualTo("https://models.example.com/whisper/ggml-base-q5_1.bin");

    [Test]
    public async Task Recommendations_PerDeviceClass()
    {
        await Assert.That(WhisperModels.GetRecommended(WhisperDeviceClass.Desktop).FileName).IsEqualTo("ggml-base.bin");
        await Assert.That(WhisperModels.GetRecommended(WhisperDeviceClass.Desktop, englishOnly: true).FileName).IsEqualTo("ggml-base.en.bin");
        await Assert.That(WhisperModels.GetRecommended(WhisperDeviceClass.Mobile).FileName).IsEqualTo("ggml-base-q5_1.bin");
        await Assert.That(WhisperModels.GetRecommended(WhisperDeviceClass.SingleBoardComputer, true).FileName).IsEqualTo("ggml-tiny.en-q5_1.bin");
    }

    [Test]
    public async Task DetectDeviceClass_Heuristics()
    {
        await Assert.That(WhisperModels.DetectDeviceClass(true, false, Architecture.Arm64, 6)).IsEqualTo(WhisperDeviceClass.Mobile);
        await Assert.That(WhisperModels.DetectDeviceClass(false, true, Architecture.Arm64, 4)).IsEqualTo(WhisperDeviceClass.SingleBoardComputer);
        await Assert.That(WhisperModels.DetectDeviceClass(false, true, Architecture.Arm64, 64)).IsEqualTo(WhisperDeviceClass.Desktop);
        await Assert.That(WhisperModels.DetectDeviceClass(false, false, Architecture.Arm64, 4)).IsEqualTo(WhisperDeviceClass.Desktop);
        await Assert.That(WhisperModels.DetectDeviceClass(false, true, Architecture.X64, 2)).IsEqualTo(WhisperDeviceClass.Desktop);
    }
}
