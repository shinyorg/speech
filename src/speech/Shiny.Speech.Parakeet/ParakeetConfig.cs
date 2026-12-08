namespace Shiny.Speech.Parakeet;

/// <summary>
/// Options for on-device Parakeet speech-to-text. The model is read when it's first loaded, and again after it's
/// let go (see <see cref="UnloadAfter"/>), so a change of <see cref="Model"/> takes effect at the next load.
/// </summary>
public record ParakeetConfig
{
    /// <summary>
    /// Which model to run. Default: <see cref="ParakeetModel.TdtV3"/> (25 languages). <see cref="ParakeetModel.Ultra"/>,
    /// <see cref="ParakeetModel.Redux"/> and <see cref="ParakeetModel.Phonon2English"/> are iOS and Mac Catalyst only.
    /// </summary>
    public ParakeetModel Model { get; set; } = ParakeetModel.TdtV3;

    /// <summary>
    /// Folder holding a model's files you supplied yourself: on macOS, Windows, Linux and Android sherpa-onnx's
    /// <c>encoder.int8.onnx</c>, <c>decoder.int8.onnx</c>, <c>joiner.int8.onnx</c> and <c>tokens.txt</c>; on iOS and Mac
    /// Catalyst the Core ML bundles and vocabulary of <see cref="Model"/> (see <see cref="ParakeetModelInfo.RequiredEntries"/>).
    /// Leave null to use the catalog model under <see cref="ModelDirectory"/>.
    /// </summary>
    public string? ModelPath { get; set; }

    /// <summary>
    /// Where downloaded models are kept, a folder per model. Default: <see cref="ParakeetModelStore.DefaultModelDirectory"/>
    /// (<c>~/Library/Application Support/shiny.speech/parakeet</c> on macOS, <c>%LOCALAPPDATA%\shiny.speech\parakeet</c>
    /// on Windows, <c>$XDG_DATA_HOME/shiny.speech/parakeet</c> on Linux, the app's private folder on Android, iOS and Mac
    /// Catalyst).
    /// </summary>
    public string? ModelDirectory { get; set; }

    /// <summary>
    /// Download the model on first use when it isn't on disk. Set false to have the app download it from its own UI
    /// (<see cref="IParakeetModelStore.DownloadAsync"/>); a missing model then throws. Default: true.
    /// </summary>
    public bool AutoDownloadModel { get; set; } = true;

    /// <summary>
    /// sherpa-onnx inference threads. Default: 4, or fewer on a machine with fewer cores: measured on Apple silicon, more
    /// threads than that is slower, not faster. Not used on iOS and Mac Catalyst (Core ML schedules its own work).
    /// </summary>
    public int? Threads { get; set; }

    /// <summary>
    /// sherpa-onnx's onnxruntime execution provider. Default: <c>"cpu"</c>. <c>"coreml"</c> is accepted but was slower and
    /// used far more memory than the CPU when measured on Apple silicon. Not used on iOS and Mac Catalyst, which run the
    /// model's own Core ML build on the Neural Engine.
    /// </summary>
    public string Provider { get; set; } = "cpu";

    /// <summary>
    /// Let the loaded model go after it has been idle this long: with sherpa-onnx it takes about two gigabytes of memory
    /// while loaded and reloads in about a second; with Core ML it reloads in a fraction of a second once its first load
    /// (several seconds, while Core ML compiles it for the device) is done. Null keeps it loaded. Default: 10 minutes.
    /// </summary>
    public TimeSpan? UnloadAfter { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>Live recognition: 16-bit RMS above which a 20 ms frame counts as speech. Default: 500.</summary>
    public int SilenceRmsThreshold { get; set; } = 500;

    /// <summary>Live recognition: an utterance shorter than this is dropped as noise. Default: 300 ms.</summary>
    public int MinUtteranceDurationMs { get; set; } = 300;

    /// <summary>
    /// Live recognition: an utterance longer than this is decoded as it stands, without waiting for a pause.
    /// Parakeet reads long stretches well, so this is longer than Whisper's 30 seconds. Default: 60 s.
    /// </summary>
    public int MaxUtteranceDurationMs { get; set; } = 60_000;

    /// <summary>The longest one transcription may take before it's given up. Default: 5 minutes.</summary>
    public TimeSpan TranscriptionTimeout { get; set; } = TimeSpan.FromMinutes(5);

    internal int ThreadCount => this.Threads is > 0 ? this.Threads.Value : Math.Clamp(Environment.ProcessorCount - 1, 1, 4);
}
