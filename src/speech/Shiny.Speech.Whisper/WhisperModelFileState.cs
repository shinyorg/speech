namespace Shiny.Speech.Whisper;

/// <summary>What is on disk at a model's path — see <see cref="IWhisperModelStore.GetFileState(Whisper.net.Ggml.GgmlType, Whisper.net.Ggml.QuantizationType)"/>.</summary>
public enum WhisperModelFileState
{
    /// <summary>There is no file.</summary>
    Missing,

    /// <summary>A file exists but its size does not match the catalog — usually a partial download.</summary>
    WrongSize,

    /// <summary>A file exists but is not a ggml model (an HTML error page saved by a downloader, for example).</summary>
    NotAModel,

    /// <summary>The file is a ggml model of the expected size and can be loaded.</summary>
    Ready
}
