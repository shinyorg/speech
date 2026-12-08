using Microsoft.Extensions.Logging;

namespace Shiny.Speech.Parakeet;

/// <summary>A loaded model: sherpa-onnx on macOS, Windows, Linux and Android, Core ML on iOS and Mac Catalyst.</summary>
interface IParakeetEngine : IDisposable
{
    /// <summary>Decodes 16 kHz mono float samples in [-1, 1] into the model's raw text.</summary>
    Task<string> TranscribeAsync(float[] samples, CancellationToken cancellationToken);
}

static partial class ParakeetEngine
{
    /// <summary>Loads a model from a folder that holds all of its files.</summary>
    public static partial Task<IParakeetEngine> LoadAsync(string directory, ParakeetModelInfo model, ParakeetConfig config, ILogger logger, CancellationToken cancellationToken);
}
