using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shiny.Speech;
using Shiny.Speech.Cloud;
using Shiny.Speech.Whisper;
using Whisper.net.Ggml;

namespace Shiny;

public static class WhisperSpeechServiceCollectionExtensions
{
    /// <summary>
    /// Registers Whisper file transcription without live recognition: <see cref="WhisperConfig"/>,
    /// <see cref="IWhisperModelStore"/> (download / delete / status), <see cref="WhisperFactoryCache"/>
    /// (one loaded model per process) and <see cref="IWhisperTranscriber"/>. Needs no microphone and no
    /// <c>IAudioSource</c>, and works on every OS Whisper.net ships natives for.
    /// </summary>
    /// <example>
    /// <code>
    /// services.AddWhisperTranscriber(new WhisperConfig { ModelType = GgmlType.BaseEn });
    /// var text = (await transcriber.TranscribeFileAsync("note.wav")).Text;
    /// </code>
    /// </example>
    public static IServiceCollection AddWhisperTranscriber(
        this IServiceCollection services,
        WhisperConfig? config = null)
    {
        services.TryAddSingleton(config ?? new WhisperConfig());
        services.TryAddSingleton<IWhisperModelStore, WhisperModelStore>();
        services.TryAddSingleton<WhisperFactoryCache>();
        services.TryAddSingleton<IWhisperTranscriber, WhisperTranscriber>();
        return services;
    }

    /// <summary>
    /// Registers on-device, offline speech-to-text (<see cref="ISpeechToTextService"/>) backed by
    /// Whisper through whisper.cpp, plus everything <see cref="AddWhisperTranscriber"/> registers. Works
    /// on macOS, Windows, Linux, iOS and Android, and does not need the OS recognizer (macOS Dictation
    /// or Siri can be off).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Live recognition reads the microphone through <c>Shiny.Audio.IAudioSource</c>, which is
    /// registered for you on iOS, Mac Catalyst, macOS, Android and Windows. On Linux call
    /// <c>services.AddLinuxAudio()</c> (Shiny.Audio.Linux) first.
    /// </para>
    /// <para>
    /// This replaces any <see cref="ISpeechToTextService"/> registered earlier only if it is registered
    /// after it — call either this or <c>AddSpeechToText()</c> (the OS recognizer), not both.
    /// </para>
    /// <para>Speech-to-text only — there is no Whisper text-to-speech.</para>
    /// </remarks>
    /// <example>
    /// <code>
    /// services.AddWhisperSpeechToText(new WhisperConfig
    /// {
    ///     ModelType = GgmlType.BaseEn,
    ///     AutoDownloadModel = false   // the app downloads the model from its own UI
    /// });
    /// </code>
    /// </example>
    public static IServiceCollection AddWhisperSpeechToText(
        this IServiceCollection services,
        WhisperConfig? config = null)
    {
        services.AddWhisperTranscriber(config);
        services.AddAudioSource();
        services.TryAddSingleton<WhisperSpeechToTextProvider>();
        services.AddSingleton<ISpeechToTextProvider>(sp => sp.GetRequiredService<WhisperSpeechToTextProvider>());
        services.AddSingleton<ISpeechToTextService, CloudSpeechToText>();
        return services;
    }

    /// <summary>
    /// Registers on-device Whisper speech-to-text with a specific model, leaving everything else at its
    /// default.
    /// </summary>
    /// <param name="modelType">The model — see <see cref="WhisperModels.All"/> and <see cref="WhisperModels.GetRecommended(bool)"/>.</param>
    /// <param name="quantization">Optional quantization: smaller and faster for a modest accuracy cost.</param>
    public static IServiceCollection AddWhisperSpeechToText(
        this IServiceCollection services,
        GgmlType modelType,
        QuantizationType quantization = QuantizationType.NoQuantization)
        => services.AddWhisperSpeechToText(new WhisperConfig
        {
            ModelType = modelType,
            Quantization = quantization
        });
}
