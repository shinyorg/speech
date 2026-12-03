using Whisper.net.Ggml;

namespace Shiny.Speech.Whisper;

/// <summary>
/// The catalog of downloadable Whisper models: names, file names, direct download URLs, exact sizes,
/// SHA-256 hashes and a one-line "good for" — enough to build a model picker and to download a model
/// with the library's <see cref="IWhisperModelStore"/> or with a downloader of your own.
/// </summary>
/// <remarks>
/// Files come from the official whisper.cpp model repository on Hugging Face
/// (<c>huggingface.co/ggerganov/whisper.cpp</c>). Sizes and hashes are the values Hugging Face
/// publishes for those files. Model/quantization pairs that are not in the catalog can still be
/// configured: they are downloaded from the Whisper.net model repository, without size or hash checks.
/// </remarks>
public static class WhisperModels
{
    /// <summary>The Hugging Face repository the catalog's files are served from.</summary>
    public const string WhisperCppRepository = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/";

    /// <summary>The repository Whisper.net's own downloader uses; it carries every quantization of every model.</summary>
    public const string WhisperNetRepository = "https://huggingface.co/sandrohanea/whisper.net/resolve/v4/";

    /// <summary>Every model in the catalog, smallest first within each family.</summary>
    public static IReadOnlyList<WhisperModelInfo> All { get; } =
    [
        Entry(GgmlType.Tiny, QuantizationType.NoQuantization, "Tiny", 77691713, "be07e048e1e599ad46341c8d2a135645097a538221678b7acdd1b1919c6e1b21", 5, 1,
            "Fastest and smallest; fine for short commands, rough on dictation"),
        Entry(GgmlType.TinyEn, QuantizationType.NoQuantization, "Tiny (English)", 77704715, "921e4cf8686fdd993dcd081a5da5b6c365bfde1162e72b08d75ac75289920b1f", 5, 2,
            "Short English commands on slow hardware"),
        Entry(GgmlType.Tiny, QuantizationType.Q5_1, "Tiny, compact", 32152673, "818710568da3ca15689e31a743197b520007872ff9576237bda97bd1b469c3d7", 5, 1,
            "The smallest download; Raspberry Pi 3/4 and phones short on storage"),
        Entry(GgmlType.TinyEn, QuantizationType.Q5_1, "Tiny (English), compact", 32166155, "c77c5766f1cef09b6b7d47f21b546cbddd4157886b3b5d6d4f709e91e66c7c2b", 5, 2,
            "English commands on a Raspberry Pi"),

        Entry(GgmlType.Base, QuantizationType.NoQuantization, "Base", 147951465, "60ed5bc3dd14eea856493d334349b405782ddcaf0028d4b5df4088345fba2efe", 4, 2,
            "Good everyday default for many languages on a desktop or laptop"),
        Entry(GgmlType.BaseEn, QuantizationType.NoQuantization, "Base (English)", 147964211, "a03779c86df3323075f5e796cb2ce5029f00ec8869eee3fdfb897afe36c6d002", 4, 3,
            "Good everyday default for English voice notes and dictation"),
        Entry(GgmlType.Base, QuantizationType.Q5_1, "Base, compact", 59707625, "422f1ae452ade6f30a004d7e5c6a43195e4433bc370bf23fac9cc591f01a8898", 4, 2,
            "Multilingual on phones and a Raspberry Pi 5"),
        Entry(GgmlType.BaseEn, QuantizationType.Q5_1, "Base (English), compact", 59721011, "4baf70dd0d7c4247ba2b81fafd9c01005ac77c2f9ef064e00dcf195d0e2fdd2f", 4, 3,
            "English on phones and a Raspberry Pi 5"),

        Entry(GgmlType.Small, QuantizationType.NoQuantization, "Small", 487601967, "1be3a9b2063867b937e64e2ec7483364a79917e157fa98c5d94b5c1fffea987b", 3, 3,
            "Noticeably better accuracy and languages; wants a recent desktop"),
        Entry(GgmlType.SmallEn, QuantizationType.NoQuantization, "Small (English)", 487614201, "c6138d6d58ecc8322097e0f987c32f1be8bb0a18532a3f88f734d1bbf9c41e5d", 3, 4,
            "Accurate English dictation on a recent desktop"),
        Entry(GgmlType.Small, QuantizationType.Q5_1, "Small, compact", 190085487, "ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb", 3, 3,
            "Small's accuracy at under half the download"),
        Entry(GgmlType.SmallEn, QuantizationType.Q5_1, "Small (English), compact", 190098681, "bfdff4894dcb76bbf647d56263ea2a96645423f1669176f4844a1bf8e478ad30", 3, 4,
            "Accurate English at under half the download"),

        Entry(GgmlType.Medium, QuantizationType.NoQuantization, "Medium", 1533763059, "6c14d5adee5f86394037b4e4e8b59f1673b6cee10e3cf0b11bbdbee79c156208", 2, 4,
            "High accuracy in many languages; a fast desktop or a GPU"),
        Entry(GgmlType.MediumEn, QuantizationType.NoQuantization, "Medium (English)", 1533774781, "cc37e93478338ec7700281a7ac30a10128929eb8f427dda2e865faa8f6da4356", 2, 5,
            "High-accuracy English; a fast desktop or a GPU"),
        Entry(GgmlType.Medium, QuantizationType.Q5_0, "Medium, compact", 539212467, "19fea4b380c3a618ec4723c3eef2eb785ffba0d0538cf43f8f235e7b3b34220f", 2, 4,
            "Medium's accuracy at a third of the download"),

        Entry(GgmlType.LargeV3Turbo, QuantizationType.NoQuantization, "Large v3 Turbo", 1624555275, "1fc70f774d38eb169993ac391eea357ef47c88757ef72ee5943879b7e8e2bc69", 2, 5,
            "Near-Large accuracy at several times Large's speed; Apple silicon or a GPU"),
        Entry(GgmlType.LargeV3Turbo, QuantizationType.Q5_0, "Large v3 Turbo, compact", 574041195, "394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2", 2, 5,
            "The best accuracy per megabyte; Apple silicon or a GPU"),
        Entry(GgmlType.LargeV3, QuantizationType.NoQuantization, "Large v3", 3095033483, "64d182b440b98d5203c4f9bd541544d84c605196c4f7b845dfa11fb23594d1e2", 1, 5,
            "The most accurate; slow without a GPU, servers and workstations"),
        Entry(GgmlType.LargeV3, QuantizationType.Q5_0, "Large v3, compact", 1081140203, "d75795ecff3f83b5faa89d1900604ad8c780abd5739fae406de19f23ecd98ad1", 1, 5,
            "Large v3 at a third of the download")
    ];

    /// <summary>The catalog entry for a model/quantization pair, or <c>null</c> when it is not in the catalog.</summary>
    public static WhisperModelInfo? Find(GgmlType type, QuantizationType quantization = QuantizationType.NoQuantization)
        => All.FirstOrDefault(x => x.Type == type && x.Quantization == quantization);

    /// <summary>The catalog entry for a cache file name such as <c>ggml-base.en.bin</c>, or <c>null</c>.</summary>
    public static WhisperModelInfo? FindByFileName(string fileName)
        => All.FirstOrDefault(x => String.Equals(x.FileName, fileName, StringComparison.OrdinalIgnoreCase));

    /// <summary>The catalog entry for the model a <see cref="WhisperConfig"/> selects, or <c>null</c>.</summary>
    public static WhisperModelInfo? Find(WhisperConfig config)
        => Find(config.ModelType, config.Quantization);

    /// <summary>
    /// The recommended model for a class of device:
    /// <list type="bullet">
    /// <item><description><b>Desktop</b> — <c>Base</c> (<c>BaseEn</c> when <paramref name="englishOnly"/>), 148 MB: fast on any recent Mac or PC and good enough for voice notes and dictation.</description></item>
    /// <item><description><b>Mobile</b> — <c>Base</c> Q5_1 (<c>BaseEn</c> Q5_1), 60 MB: Base's accuracy at a phone-friendly size.</description></item>
    /// <item><description><b>Single-board computer</b> — <c>Tiny</c> Q5_1 (<c>TinyEn</c> Q5_1), 32 MB: comfortably faster than realtime on a Raspberry Pi 4.</description></item>
    /// </list>
    /// </summary>
    /// <param name="deviceClass">The hardware the model will run on.</param>
    /// <param name="englishOnly">Pick the English-only variant, which is more accurate when you only need English.</param>
    public static WhisperModelInfo GetRecommended(WhisperDeviceClass deviceClass, bool englishOnly = false) => deviceClass switch
    {
        WhisperDeviceClass.Mobile => Find(englishOnly ? GgmlType.BaseEn : GgmlType.Base, QuantizationType.Q5_1)!,
        WhisperDeviceClass.SingleBoardComputer => Find(englishOnly ? GgmlType.TinyEn : GgmlType.Tiny, QuantizationType.Q5_1)!,
        _ => Find(englishOnly ? GgmlType.BaseEn : GgmlType.Base)!
    };

    /// <summary>The recommended model for the device this code is running on (see <see cref="CurrentDeviceClass"/>).</summary>
    public static WhisperModelInfo GetRecommended(bool englishOnly = false)
        => GetRecommended(CurrentDeviceClass, englishOnly);

    /// <summary>
    /// A best guess at this device's class: iOS and Android are <see cref="WhisperDeviceClass.Mobile"/>;
    /// Linux on ARM with four cores or fewer is a <see cref="WhisperDeviceClass.SingleBoardComputer"/>;
    /// everything else is a <see cref="WhisperDeviceClass.Desktop"/>.
    /// </summary>
    public static WhisperDeviceClass CurrentDeviceClass => DetectDeviceClass(
        OperatingSystem.IsIOS() || OperatingSystem.IsAndroid(),
        OperatingSystem.IsLinux(),
        System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture,
        Environment.ProcessorCount
    );

    internal static WhisperDeviceClass DetectDeviceClass(
        bool isMobile,
        bool isLinux,
        System.Runtime.InteropServices.Architecture architecture,
        int processorCount)
    {
        if (isMobile)
            return WhisperDeviceClass.Mobile;

        var isArm = architecture is System.Runtime.InteropServices.Architecture.Arm or System.Runtime.InteropServices.Architecture.Arm64;
        return isLinux && isArm && processorCount <= 4
            ? WhisperDeviceClass.SingleBoardComputer
            : WhisperDeviceClass.Desktop;
    }

    /// <summary>
    /// The cache file name for a model/quantization pair — whisper.cpp's own <c>ggml-base.en.bin</c>
    /// naming, suffixed with the quantization (<c>ggml-base.en-q5_1.bin</c>).
    /// </summary>
    public static string GetFileName(GgmlType type, QuantizationType quantization = QuantizationType.NoQuantization)
        => $"{GetModelName(type)}{GetQuantizationSuffix(quantization)}.bin";

    /// <summary>
    /// The download URL for a model/quantization pair: the catalog entry's whisper.cpp URL when there
    /// is one, otherwise the Whisper.net repository (which carries every quantization).
    /// </summary>
    /// <param name="baseUri">Optional mirror; the file name is appended to it.</param>
    public static Uri GetDownloadUri(GgmlType type, QuantizationType quantization = QuantizationType.NoQuantization, Uri? baseUri = null)
    {
        if (baseUri != null)
            return new Uri(EnsureTrailingSlash(baseUri), GetFileName(type, quantization));

        var entry = Find(type, quantization);
        return entry?.DownloadUri ?? new Uri(
            $"{WhisperNetRepository}{GetWhisperNetFolder(quantization)}/{GetModelName(type)}.bin"
        );
    }

    static Uri EnsureTrailingSlash(Uri uri)
    {
        var text = uri.ToString();
        return text.EndsWith('/') ? uri : new Uri(text + "/");
    }

    static WhisperModelInfo Entry(
        GgmlType type,
        QuantizationType quantization,
        string displayName,
        long sizeBytes,
        string sha256,
        int speed,
        int accuracy,
        string goodFor)
    {
        var fileName = GetFileName(type, quantization);
        var isEnglishOnly = type is GgmlType.TinyEn or GgmlType.BaseEn or GgmlType.SmallEn or GgmlType.MediumEn;
        return new WhisperModelInfo(
            type,
            quantization,
            displayName,
            fileName,
            new Uri(WhisperCppRepository + fileName),
            sizeBytes,
            sha256,
            isEnglishOnly,
            speed,
            accuracy,
            goodFor
        );
    }

    static string GetModelName(GgmlType type) => type switch
    {
        GgmlType.Tiny => "ggml-tiny",
        GgmlType.TinyEn => "ggml-tiny.en",
        GgmlType.Base => "ggml-base",
        GgmlType.BaseEn => "ggml-base.en",
        GgmlType.Small => "ggml-small",
        GgmlType.SmallEn => "ggml-small.en",
        GgmlType.Medium => "ggml-medium",
        GgmlType.MediumEn => "ggml-medium.en",
        GgmlType.LargeV1 => "ggml-large-v1",
        GgmlType.LargeV2 => "ggml-large-v2",
        GgmlType.LargeV3 => "ggml-large-v3",
        GgmlType.LargeV3Turbo => "ggml-large-v3-turbo",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown ggml model type")
    };

    static string GetQuantizationSuffix(QuantizationType quantization) => quantization switch
    {
        QuantizationType.NoQuantization => "",
        QuantizationType.Q4_0 => "-q4_0",
        QuantizationType.Q4_1 => "-q4_1",
        QuantizationType.Q5_0 => "-q5_0",
        QuantizationType.Q5_1 => "-q5_1",
        QuantizationType.Q8_0 => "-q8_0",
        _ => throw new ArgumentOutOfRangeException(nameof(quantization), quantization, "Unknown quantization type")
    };

    static string GetWhisperNetFolder(QuantizationType quantization) => quantization == QuantizationType.NoQuantization
        ? "classic"
        : GetQuantizationSuffix(quantization).TrimStart('-');
}
