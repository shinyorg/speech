using Microsoft.Extensions.Logging;

namespace Shiny.Speech.Parakeet;

static partial class ParakeetEngine
{
    public static partial async Task<IParakeetEngine> LoadAsync(string directory, ParakeetModelInfo model, ParakeetConfig config, ILogger logger, CancellationToken cancellationToken)
    {
        if (!model.IsSupported)
            throw new PlatformNotSupportedException($"{model.DisplayName} needs iOS / Mac Catalyst {model.MinimumIosVersion} or later.");

        logger.LogInformation("Loading Parakeet {Model} (Core ML) from {Directory}", model.DisplayName, directory);
        var loading = ParakeetNative.LoadAsync(directory, model.NativeId);
        try
        {
            return new CoreMLParakeetEngine(await loading.WaitAsync(cancellationToken).ConfigureAwait(false));
        }
        catch (OperationCanceledException)
        {
            // The load can't be stopped part way: let the model go when it arrives.
            _ = loading.ContinueWith(t => ParakeetNative.Release(t.Result), CancellationToken.None, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
            throw;
        }
    }
}

/// <summary>A Core ML model loaded by FluidAudio, held by the native wrapper.</summary>
sealed class CoreMLParakeetEngine(nint model) : IParakeetEngine
{
    // FluidAudio refuses less than 0.3 s of audio, and a quick tap of a push-to-talk key is shorter than that. Trailing
    // silence doesn't change what's transcribed, so short clips are padded (to 0.5 s, clear of the limit).
    const int MinimumSamples = ParakeetAudio.SampleRate / 2;

    nint model = model;

    public Task<string> TranscribeAsync(float[] samples, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(this.model == 0, this);
        if (samples.Length < MinimumSamples)
            Array.Resize(ref samples, MinimumSamples);

        // A transcription under way can't be stopped; the caller stops waiting and the native side finishes on its own.
        return ParakeetNative.TranscribeAsync(this.model, samples).WaitAsync(cancellationToken);
    }

    public void Dispose()
    {
        var model = Interlocked.Exchange(ref this.model, 0);
        // A transcription still under way keeps the model until it finishes.
        if (model != 0)
            ParakeetNative.Release(model);
    }
}
