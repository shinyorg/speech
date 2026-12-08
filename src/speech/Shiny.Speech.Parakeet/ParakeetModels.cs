namespace Shiny.Speech.Parakeet;

/// <summary>
/// The catalog of Parakeet models on Hugging Face, pinned to a revision, with every file's exact size and SHA-256 so a
/// download can be checked before it's used. On macOS, Windows, Linux and Android these are sherpa-onnx's int8 exports;
/// on iOS and Mac Catalyst they are Core ML builds, and <see cref="Ultra"/>, <see cref="Redux"/> and
/// <see cref="Phonon2English"/> are offered as well.
/// </summary>
public static class ParakeetModels
{
    const string License = "CC-BY-4.0";

    /// <summary>sherpa-onnx's Parakeet TDT 0.6B v3, int8: 25 European languages, about 670 MB.</summary>
    internal static readonly ParakeetModelInfo SherpaTdtV3 = new(
        ParakeetModel.TdtV3,
        "Parakeet v3 (25 languages)",
        "parakeet-tdt-0.6b-v3-int8",
        new Uri("https://huggingface.co/csukuangfj/sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8/resolve/ed5d745623472f97cfc2e6c2916ee248798fc5a8/"),
        [
            new("encoder.int8.onnx", 652_282_294, "1afbe69c1ffdabee94755f42e4daf1d93549131a3da11356bda84fcef0f2c479"),
            new("decoder.int8.onnx", 11_845_274, "0222a86147299d4dee90edf95b6d13827edb42ad8b7c9cf0b2582f030937c0b5"),
            new("joiner.int8.onnx", 6_355_277, "cbd02f3696e9944970111fb439d9c3fd365a80374565f13f2b9c7007d253fc98"),
            new("tokens.txt", 93_939, "d58544679ea4bc6ac563d1f545eb7d474bd6cfa467f0a6e2c1dc1c7d37e3c35d")
        ],
        ["bg", "hr", "cs", "da", "nl", "en", "et", "fi", "fr", "de", "el", "hu", "it", "lv", "lt", "mt", "pl", "pt", "ro", "sk", "sl", "es", "sv", "ru", "uk"],
        License
    );

    /// <summary>sherpa-onnx's Parakeet TDT 0.6B v2, int8: English only, about 660 MB.</summary>
    internal static readonly ParakeetModelInfo SherpaTdtV2English = new(
        ParakeetModel.TdtV2English,
        "Parakeet v2 (English)",
        "parakeet-tdt-0.6b-v2-int8",
        new Uri("https://huggingface.co/csukuangfj/sherpa-onnx-nemo-parakeet-tdt-0.6b-v2-int8/resolve/84b478d541cdbf0c296a7ab5f1e20a6f8f998114/"),
        [
            new("encoder.int8.onnx", 652_282_309, "92a10bd9c23936ea0566c29f963bc57c2a5df4261b6a8921c39abea66557ca8b"),
            new("decoder.int8.onnx", 7_257_753, "4d097bae3bac5c96018d5293ba39f1b657296102b142affda40378f38b020f41"),
            new("joiner.int8.onnx", 1_739_080, "77a29f3e5ac7d37074e0af465391b80f314015d5b97f0f90c6c7767f1d56f428"),
            new("tokens.txt", 9_384, "ec182b70dd42113aff6c5372c75cac58c952443eb22322f57bbd7f53977d497d")
        ],
        ["en"],
        License
    );

#if PARAKEET_COREML
    /// <summary>Parakeet TDT 0.6B v3: 25 European languages. On iOS and Mac Catalyst the Core ML build (about 480 MB), elsewhere sherpa-onnx's int8 export (about 670 MB).</summary>
    public static readonly ParakeetModelInfo TdtV3 = ParakeetCoreMLCatalog.TdtV3;

    /// <summary>Parakeet TDT 0.6B v2: English only. On iOS and Mac Catalyst the Core ML build (about 465 MB), elsewhere sherpa-onnx's int8 export (about 660 MB).</summary>
    public static readonly ParakeetModelInfo TdtV2English = ParakeetCoreMLCatalog.TdtV2English;
#else
    /// <summary>Parakeet TDT 0.6B v3: 25 European languages. On iOS and Mac Catalyst the Core ML build (about 480 MB), elsewhere sherpa-onnx's int8 export (about 670 MB).</summary>
    public static readonly ParakeetModelInfo TdtV3 = SherpaTdtV3;

    /// <summary>Parakeet TDT 0.6B v2: English only. On iOS and Mac Catalyst the Core ML build (about 465 MB), elsewhere sherpa-onnx's int8 export (about 660 MB).</summary>
    public static readonly ParakeetModelInfo TdtV2English = SherpaTdtV2English;
#endif

    /// <summary>
    /// Parakeet Ultra (iOS and Mac Catalyst only): more accurate than v3 in every language at the same speed. 25
    /// languages, about 630 MB. Elsewhere <see cref="ParakeetModelInfo.IsSupported"/> is false.
    /// </summary>
    public static readonly ParakeetModelInfo Ultra = ParakeetCoreMLCatalog.Ultra;

    /// <summary>
    /// Parakeet Redux (iOS and Mac Catalyst 18 or later): the smallest download, about 220 MB, for 25 languages. Its
    /// first load compiles for several minutes.
    /// </summary>
    public static readonly ParakeetModelInfo Redux = ParakeetCoreMLCatalog.Redux;

    /// <summary>Phonon-2 (iOS and Mac Catalyst 18 or later): English only, the fastest model, about 380 MB.</summary>
    public static readonly ParakeetModelInfo Phonon2English = ParakeetCoreMLCatalog.Phonon2English;

    /// <summary>Every model this platform has, whether or not this OS version can load it.</summary>
    internal static IReadOnlyList<ParakeetModelInfo> Catalog { get; } = ParakeetPlatform.Runtime == ParakeetRuntime.CoreML
        ? [TdtV3, TdtV2English, Ultra, Redux, Phonon2English]
        : [TdtV3, TdtV2English];

    /// <summary>
    /// Every model that runs on this device, the default first: v3 and v2 everywhere, plus Ultra, and on iOS 18 or
    /// later Redux and Phonon-2, on iOS and Mac Catalyst.
    /// </summary>
    public static IReadOnlyList<ParakeetModelInfo> All { get; } = Catalog.Where(m => m.IsSupported).ToList();

    /// <summary>A model by name, as this platform runs it.</summary>
    /// <exception cref="PlatformNotSupportedException">A Core ML-only model (Ultra, Redux, Phonon-2) on a platform without Core ML.</exception>
    public static ParakeetModelInfo Get(ParakeetModel model)
        => Catalog.FirstOrDefault(m => m.Model == model)
        ?? throw new PlatformNotSupportedException($"Parakeet model {model} is a Core ML model: it runs on iOS and Mac Catalyst only.");

    /// <summary>The model to suggest: v2 for someone who only needs English (it's a little better at it), else v3.</summary>
    public static ParakeetModelInfo GetRecommended(bool englishOnly) => englishOnly ? TdtV2English : TdtV3;

    /// <summary>The best model for a language, or null when no Parakeet model transcribes it (use Whisper instead).</summary>
    public static ParakeetModelInfo? ForLanguage(string twoLetterLanguage)
        => twoLetterLanguage.Equals("en", StringComparison.OrdinalIgnoreCase) ? TdtV2English : All.FirstOrDefault(m => m.Supports(twoLetterLanguage));
}
