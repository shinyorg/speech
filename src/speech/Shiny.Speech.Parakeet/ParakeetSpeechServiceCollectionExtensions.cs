using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shiny.Speech;
using Shiny.Speech.Cloud;
using Shiny.Speech.Parakeet;

namespace Shiny;

public static class ParakeetSpeechServiceCollectionExtensions
{
    /// <summary>
    /// Registers Parakeet transcription without live recognition: <see cref="ParakeetConfig"/>,
    /// <see cref="IParakeetModelStore"/> (download / delete / state), <see cref="ParakeetRecognizerCache"/> (one loaded
    /// model per process, let go when idle) and <see cref="IParakeetTranscriber"/>. Needs no microphone: the shape for
    /// push to talk (keep the audio while a key is held, transcribe it when it's let go) and for files.
    /// </summary>
    /// <example>
    /// <code>
    /// services.AddParakeetTranscriber(new ParakeetConfig { Model = ParakeetModel.TdtV2English });
    /// var text = (await transcriber.TranscribeFileAsync("note.wav")).Text;
    /// </code>
    /// </example>
    public static IServiceCollection AddParakeetTranscriber(this IServiceCollection services, ParakeetConfig? config = null)
    {
        services.TryAddSingleton(config ?? new ParakeetConfig());
        services.TryAddSingleton<IParakeetModelStore, ParakeetModelStore>();
        services.TryAddSingleton<ParakeetRecognizerCache>();
        services.TryAddSingleton<IParakeetTranscriber, ParakeetTranscriber>();
        return services;
    }

    /// <summary>
    /// Registers on-device, offline speech-to-text (<see cref="ISpeechToTextService"/>) backed by Parakeet through
    /// sherpa-onnx (macOS, Windows, Linux and Android) or Core ML on the Neural Engine (iOS and Mac Catalyst 17 or later),
    /// plus everything <see cref="AddParakeetTranscriber"/> registers. Doesn't need the OS recognizer.
    /// </summary>
    /// <remarks>
    /// Live recognition reads the microphone through <c>Shiny.Audio.IAudioSource</c> (on Linux call
    /// <c>services.AddLinuxAudio()</c> first). Call either this, <c>AddWhisperSpeechToText()</c> or
    /// <c>AddSpeechToText()</c> for <see cref="ISpeechToTextService"/>, not several; to offer more than one, register
    /// <see cref="ParakeetSpeechToTextProvider"/> yourself and wrap it in a <see cref="CloudSpeechToText"/>.
    /// </remarks>
    public static IServiceCollection AddParakeetSpeechToText(this IServiceCollection services, ParakeetConfig? config = null)
    {
        services.AddParakeetTranscriber(config);
        services.AddAudioSource();
        services.TryAddSingleton<ParakeetSpeechToTextProvider>();
        services.AddSingleton<ISpeechToTextProvider>(sp => sp.GetRequiredService<ParakeetSpeechToTextProvider>());
        services.AddSingleton<ISpeechToTextService, CloudSpeechToText>();
        return services;
    }

    /// <summary>Registers on-device Parakeet speech-to-text with a specific model, everything else at its default.</summary>
    public static IServiceCollection AddParakeetSpeechToText(this IServiceCollection services, ParakeetModel model)
        => services.AddParakeetSpeechToText(new ParakeetConfig { Model = model });
}
