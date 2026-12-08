namespace Shiny.Speech.Parakeet;

/// <summary>The Parakeet models in the catalog (<see cref="ParakeetModels.All"/>).</summary>
public enum ParakeetModel
{
    /// <summary>
    /// Parakeet TDT 0.6B v3: 25 European languages (Bulgarian, Croatian, Czech, Danish, Dutch, English, Estonian,
    /// Finnish, French, German, Greek, Hungarian, Italian, Latvian, Lithuanian, Maltese, Polish, Portuguese,
    /// Romanian, Slovak, Slovenian, Spanish, Swedish, Russian and Ukrainian), detected automatically.
    /// </summary>
    TdtV3,

    /// <summary>Parakeet TDT 0.6B v2: English only, slightly more accurate in English than v3.</summary>
    TdtV2English,

    /// <summary>
    /// Parakeet Ultra (iOS and Mac Catalyst only): a post-training of v3 that is more accurate than v3 in every
    /// language at the same speed. Same 25 languages.
    /// </summary>
    Ultra,

    /// <summary>
    /// Parakeet Redux (iOS and Mac Catalyst 18 or later): a 2-bit re-training of v3, the smallest download (about
    /// 220 MB). Same 25 languages; a little less accurate in English. Its first load compiles for several minutes
    /// (about 7 on an Apple silicon Mac).
    /// </summary>
    Redux,

    /// <summary>Phonon-2 (iOS and Mac Catalyst 18 or later): an English-only re-training of v3, the fastest model.</summary>
    Phonon2English
}

/// <summary>What runs a model.</summary>
public enum ParakeetRuntime
{
    /// <summary>sherpa-onnx (onnxruntime on the CPU): macOS, Windows, Linux and Android.</summary>
    SherpaOnnx,

    /// <summary>Core ML through FluidAudio, on the Neural Engine: iOS and Mac Catalyst.</summary>
    CoreML
}

/// <summary>One file of a model: its path in the model's folder, exact size, and SHA-256.</summary>
/// <param name="Name">The file's path in the model's folder, with <c>/</c> between folders, e.g. <c>encoder.int8.onnx</c> or <c>Encoder.mlmodelc/weights/weight.bin</c>.</param>
/// <param name="SizeBytes">Exact size in bytes.</param>
/// <param name="Sha256">Lower-case hex SHA-256.</param>
public sealed record ParakeetModelFile(string Name, long SizeBytes, string Sha256);

/// <summary>
/// One downloadable Parakeet model, as listed by <see cref="ParakeetModels.All"/>, in a folder of its own: sherpa-onnx's
/// int8 export of NVIDIA's NeMo model (four files: encoder, decoder, joiner and tokens) on macOS, Windows, Linux and
/// Android, or a Core ML build (compiled <c>*.mlmodelc</c> bundles and a vocabulary) on iOS and Mac Catalyst.
/// </summary>
/// <param name="Model">Which model.</param>
/// <param name="DisplayName">A short human name, e.g. <c>"Parakeet v3 (25 languages)"</c>.</param>
/// <param name="FolderName">The folder the files are cached in, under the model directory.</param>
/// <param name="BaseUri">Where the files are downloaded from: a Hugging Face <c>resolve</c> URL pinned to a revision, ending in <c>/</c>.</param>
/// <param name="Files">The files, each downloaded from <see cref="BaseUri"/> plus its name.</param>
/// <param name="Languages">ISO 639-1 codes of the languages it transcribes.</param>
/// <param name="License">The weights' licence (CC-BY-4.0: credit NVIDIA).</param>
public sealed record ParakeetModelInfo(
    ParakeetModel Model,
    string DisplayName,
    string FolderName,
    Uri BaseUri,
    IReadOnlyList<ParakeetModelFile> Files,
    IReadOnlyList<string> Languages,
    string License
)
{
    /// <summary>The download's total size in bytes.</summary>
    public long SizeBytes => this.Files.Sum(f => f.SizeBytes);

    /// <summary>English only.</summary>
    public bool IsEnglishOnly => this.Languages.Count == 1 && this.Languages[0] == "en";

    /// <summary>Where one of its files is downloaded from.</summary>
    public Uri GetDownloadUri(ParakeetModelFile file) => new(this.BaseUri, file.Name);

    /// <summary>The model can transcribe a language (an ISO 639-1 code such as <c>"fr"</c>).</summary>
    public bool Supports(string twoLetterLanguage) => this.Languages.Contains(twoLetterLanguage, StringComparer.OrdinalIgnoreCase);

    /// <summary>What runs it: sherpa-onnx, or Core ML on iOS and Mac Catalyst.</summary>
    public ParakeetRuntime Runtime { get; init; } = ParakeetRuntime.SherpaOnnx;

    /// <summary>The oldest iOS / Mac Catalyst version a Core ML model loads on (17, or 18 for Redux and Phonon-2); 0 for sherpa-onnx models.</summary>
    public int MinimumIosVersion { get; init; }

    /// <summary>The model runs on this device: its runtime is this platform's, and the OS is new enough.</summary>
    public bool IsSupported => this.Runtime == ParakeetPlatform.Runtime
        && (this.MinimumIosVersion == 0 || OperatingSystem.IsIOSVersionAtLeast(this.MinimumIosVersion) || OperatingSystem.IsMacCatalystVersionAtLeast(this.MinimumIosVersion));

    /// <summary>The top-level files and folders the model's folder must hold (a Core ML bundle is a folder).</summary>
    public IReadOnlyList<string> RequiredEntries => this.Files.Select(f => f.Name.Split('/')[0]).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>The native wrapper's id for a Core ML model (see ShinyParakeetNative.swift); -1 for sherpa-onnx.</summary>
    internal int NativeId { get; init; } = -1;
}

/// <summary>Which runtime this build of the library carries.</summary>
static class ParakeetPlatform
{
#if PARAKEET_COREML
    public const ParakeetRuntime Runtime = ParakeetRuntime.CoreML;
#else
    public const ParakeetRuntime Runtime = ParakeetRuntime.SherpaOnnx;
#endif
}
