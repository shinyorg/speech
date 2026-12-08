using Microsoft.Extensions.Logging;
using SherpaOnnx;

namespace Shiny.Speech.Parakeet;

static partial class ParakeetEngine
{
    public static partial async Task<IParakeetEngine> LoadAsync(string directory, ParakeetModelInfo model, ParakeetConfig config, ILogger logger, CancellationToken cancellationToken)
    {
        var settings = new OfflineRecognizerConfig();
        settings.FeatConfig.SampleRate = ParakeetAudio.SampleRate;
        settings.FeatConfig.FeatureDim = 80;
        settings.ModelConfig.Transducer.Encoder = Path.Combine(directory, "encoder.int8.onnx");
        settings.ModelConfig.Transducer.Decoder = Path.Combine(directory, "decoder.int8.onnx");
        settings.ModelConfig.Transducer.Joiner = Path.Combine(directory, "joiner.int8.onnx");
        settings.ModelConfig.Tokens = Path.Combine(directory, "tokens.txt");
        settings.ModelConfig.ModelType = "nemo_transducer";
        settings.ModelConfig.NumThreads = config.ThreadCount;
        settings.ModelConfig.Provider = config.Provider;
        settings.ModelConfig.Debug = 0;

        logger.LogInformation("Loading Parakeet from {Directory} ({Threads} threads, {Provider})", directory, settings.ModelConfig.NumThreads, settings.ModelConfig.Provider);
        var recognizer = await Task.Run(() => new OfflineRecognizer(settings), cancellationToken).ConfigureAwait(false);
        return new SherpaParakeetEngine(recognizer);
    }
}

/// <summary>A sherpa-onnx recognizer.</summary>
sealed class SherpaParakeetEngine(OfflineRecognizer recognizer) : IParakeetEngine
{
    public OfflineRecognizer Recognizer { get; } = recognizer;

    public Task<string> TranscribeAsync(float[] samples, CancellationToken cancellationToken) => Task.Run(() =>
    {
        using var stream = this.Recognizer.CreateStream();
        stream.AcceptWaveform(ParakeetAudio.SampleRate, samples);
        this.Recognizer.Decode(stream);
        return stream.Result.Text;
    }, cancellationToken);

    public void Dispose() => this.Recognizer.Dispose();
}
