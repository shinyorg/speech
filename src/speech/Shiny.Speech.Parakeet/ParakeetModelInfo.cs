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
    TdtV2English
}

/// <summary>One file of a model: its name in the model's folder, exact size, and SHA-256.</summary>
/// <param name="Name">The file name, e.g. <c>encoder.int8.onnx</c>.</param>
/// <param name="SizeBytes">Exact size in bytes.</param>
/// <param name="Sha256">Lower-case hex SHA-256.</param>
public sealed record ParakeetModelFile(string Name, long SizeBytes, string Sha256);

/// <summary>
/// One downloadable Parakeet model, as listed by <see cref="ParakeetModels.All"/>: sherpa-onnx's int8 export of
/// NVIDIA's NeMo model, four files in a folder of its own (encoder, decoder, joiner and tokens).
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
}
