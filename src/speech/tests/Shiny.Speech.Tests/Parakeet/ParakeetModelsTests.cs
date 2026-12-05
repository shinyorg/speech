using Shiny.Speech.Parakeet;

namespace Shiny.Speech.Tests.Parakeet;

public class ParakeetModelsTests
{
    [Test]
    public async Task EveryModelHasItsFourFilesWithHashes()
    {
        foreach (var model in ParakeetModels.All)
        {
            await Assert.That(model.Files.Select(f => f.Name)).IsEquivalentTo(ParakeetModelStore.RequiredFiles);
            foreach (var file in model.Files)
            {
                await Assert.That(file.Sha256.Length).IsEqualTo(64);
                await Assert.That(file.SizeBytes).IsGreaterThan(0);
            }
            await Assert.That(model.BaseUri.ToString()).EndsWith("/");
            await Assert.That(model.GetDownloadUri(model.Files[0]).ToString()).StartsWith("https://huggingface.co/csukuangfj/");
        }
    }

    [Test]
    public async Task SizesAreTheSumOfTheFiles()
    {
        await Assert.That(ParakeetModels.TdtV3.SizeBytes).IsEqualTo(652_282_294L + 11_845_274 + 6_355_277 + 93_939);
        await Assert.That(ParakeetModels.TdtV3.SizeBytes).IsBetween(600_000_000L, 700_000_000L);
    }

    [Test]
    public async Task Languages()
    {
        await Assert.That(ParakeetModels.TdtV3.Languages.Count).IsEqualTo(25);
        await Assert.That(ParakeetModels.TdtV2English.IsEnglishOnly).IsTrue();
        await Assert.That(ParakeetModels.TdtV3.IsEnglishOnly).IsFalse();
        await Assert.That(ParakeetModels.TdtV3.Supports("FR")).IsTrue();
        await Assert.That(ParakeetModels.TdtV3.Supports("ja")).IsFalse();
    }

    [Test]
    public async Task Recommended()
    {
        await Assert.That(ParakeetModels.GetRecommended(englishOnly: true)).IsEqualTo(ParakeetModels.TdtV2English);
        await Assert.That(ParakeetModels.GetRecommended(englishOnly: false)).IsEqualTo(ParakeetModels.TdtV3);
        await Assert.That(ParakeetModels.ForLanguage("en")).IsEqualTo(ParakeetModels.TdtV2English);
        await Assert.That(ParakeetModels.ForLanguage("de")).IsEqualTo(ParakeetModels.TdtV3);
        await Assert.That(ParakeetModels.ForLanguage("zh")).IsNull();
    }
}
