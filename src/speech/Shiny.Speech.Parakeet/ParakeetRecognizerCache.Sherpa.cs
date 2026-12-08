using SherpaOnnx;

namespace Shiny.Speech.Parakeet;

public sealed partial class ParakeetRecognizerCache
{
    /// <summary>
    /// Runs <paramref name="decode"/> with the loaded sherpa-onnx recognizer, loading it first if need be. One at a
    /// time. Not on iOS and Mac Catalyst, where the model runs on Core ML: use <see cref="IParakeetTranscriber"/>.
    /// </summary>
    public async Task<T> UseAsync<T>(Func<OfflineRecognizer, T> decode, CancellationToken cancellationToken = default)
    {
        await this.gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var engine = (SherpaParakeetEngine)await this.LoadAsync(null, cancellationToken).ConfigureAwait(false);
            return await Task.Run(() => decode(engine.Recognizer), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            this.gate.Release();
            this.ScheduleUnload();
        }
    }
}
