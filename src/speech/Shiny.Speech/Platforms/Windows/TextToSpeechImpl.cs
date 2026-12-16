using System.Globalization;
using Microsoft.Extensions.Logging;
using Shiny.Audio;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;

namespace Shiny.Speech;

public class TextToSpeechImpl(ILogger<TextToSpeechImpl> logger) : ITextToSpeechService, IDisposable
{
    readonly SpeechSynthesizer synthesizer = new();
    MediaPlayer? mediaPlayer;

    public bool IsSupported => true;
    public bool IsSpeaking => mediaPlayer?.PlaybackSession?.PlaybackState == MediaPlaybackState.Playing;
    public bool IsPlayerAnalysisSupported => false;
    public bool CanSynthesizeToStream => false;
#pragma warning disable CS0067
    public event EventHandler<double>? AudioLevelChanged;
#pragma warning restore CS0067

    public Task<Stream> SynthesizeToStreamAsync(string text, TextToSpeechOptions? options = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("On-device text-to-speech cannot synthesize to a stream; register a cloud provider (Typecast/Azure/ElevenLabs/OpenAI).");

    public Task<IReadOnlyList<VoiceInfo>> GetVoicesAsync(CultureInfo? culture = null, CancellationToken cancellationToken = default)
    {
        var voices = SpeechSynthesizer.AllVoices;
        var results = new List<VoiceInfo>();

        foreach (var voice in voices)
        {
            var voiceCulture = new CultureInfo(voice.Language);
            if (culture == null || voiceCulture.TwoLetterISOLanguageName == culture.TwoLetterISOLanguageName)
            {
                results.Add(new VoiceInfo(voice.Id, voice.DisplayName, voiceCulture));
            }
        }

        return Task.FromResult<IReadOnlyList<VoiceInfo>>(results);
    }

    public async Task SpeakAsync(string text, TextToSpeechOptions? options = null, CancellationToken cancellationToken = default)
    {
        await StopAsync();
        options ??= new TextToSpeechOptions();

        if (options.Voice != null)
        {
            var voice = SpeechSynthesizer.AllVoices.FirstOrDefault(v => v.Id == options.Voice.Id);
            if (voice != null)
                synthesizer.Voice = voice;
        }
        else if (options.Culture != null)
        {
            var voice = SpeechSynthesizer.AllVoices.FirstOrDefault(v =>
                new CultureInfo(v.Language).TwoLetterISOLanguageName == options.Culture.TwoLetterISOLanguageName);
            if (voice != null)
                synthesizer.Voice = voice;
        }

        synthesizer.Options.SpeakingRate = Math.Clamp((double)options.SpeechRate, 0.5, 6.0);
        synthesizer.Options.AudioPitch = Math.Clamp((double)options.Pitch, 0.5, 2.0);
        synthesizer.Options.AudioVolume = Math.Clamp((double)options.Volume, 0.0, 1.0);

        // The Windows synthesizer has no expressive control, so annotations are stripped rather
        // than spoken aloud. Any Tone on the options is discarded for the same reason.
        var resolved = SpeechAnnotations.Resolve(text, options, SpeechToneCapabilities.None);

        var stream = await synthesizer.SynthesizeTextToStreamAsync(resolved.Text);
        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        mediaPlayer = new MediaPlayer();
        mediaPlayer.Source = MediaSource.CreateFromStream(stream, stream.ContentType);
        // Through the first of the speakers asked for that's still present, else the default render device.
        var preferred = AudioDevicePreference.Ordered(options.OutputDevices);
        if (await WindowsAudioDevices.FirstConnectedAsync(preferred) is { } device)
            mediaPlayer.AudioDevice = device;
        else if (preferred.Count > 0)
            logger.LogDebug("None of the chosen outputs is available; speaking through the default render device");

        mediaPlayer.MediaEnded += (_, _) => tcs.TrySetResult();
        mediaPlayer.MediaFailed += (_, args) =>
        {
            logger.LogWarning("TTS media playback failed: {Error}", args.ErrorMessage);
            tcs.TrySetException(new InvalidOperationException($"TTS playback failed: {args.ErrorMessage}"));
        };

        using var reg = cancellationToken.Register(() =>
        {
            mediaPlayer.Pause();
            tcs.TrySetResult();
        });

        mediaPlayer.Play();
        logger.LogDebug("Text-to-speech started");

        await tcs.Task;
        logger.LogDebug("Text-to-speech completed");

        mediaPlayer.Dispose();
        mediaPlayer = null;
    }

    public Task StopAsync()
    {
        if (mediaPlayer != null)
        {
            mediaPlayer.Pause();
            mediaPlayer.Dispose();
            mediaPlayer = null;
            logger.LogDebug("Text-to-speech stopped");
        }
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        mediaPlayer?.Dispose();
        synthesizer.Dispose();
    }
}
