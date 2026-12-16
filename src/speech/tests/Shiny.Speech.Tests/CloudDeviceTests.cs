using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging.Abstractions;
using Shiny.Audio;
using Shiny.Speech.Cloud;

namespace Shiny.Speech.Tests;

/// <summary>
/// The cloud recognizers and voices own no device of their own: they hand the preference lists on, to the capture
/// session and the player, where the one rule (<see cref="AudioDevicePreference"/>) picks the device.
/// </summary>
public class CloudDeviceTests
{
    static readonly AudioDevice Usb = new("usb", "USB Microphone", AudioDeviceIo.Input, AudioDeviceType.Usb, false);
    static readonly AudioDevice Headset = new("headset", "Headset", AudioDeviceIo.Input, AudioDeviceType.Bluetooth, false);
    static readonly AudioDevice Speaker = new("speaker", "Speaker", AudioDeviceIo.Output, AudioDeviceType.Usb, false);

    [Test]
    public async Task Recognition_HandsTheMicrophonesToTheCapture()
    {
        var source = new RecordingSource();
        var stt = new CloudSpeechToText(new SilentRecognizer(), source, NullLogger<CloudSpeechToText>.Instance);

        await stt.Start(new SpeechRecognitionOptions { InputDevices = [Usb, Headset] });
        await stt.Stop();

        await Assert.That(source.LastOptions).IsNotNull();
        await Assert.That(source.LastOptions!.PreferredInputs).IsEquivalentTo(new[] { Usb, Headset });
    }

    [Test]
    public async Task Recognition_WithoutMicrophones_IsTheDefault()
    {
        var source = new RecordingSource();
        var stt = new CloudSpeechToText(new SilentRecognizer(), source, NullLogger<CloudSpeechToText>.Instance);

        await stt.Start();
        await stt.Stop();

        await Assert.That(source.LastOptions!.PreferredInputs).IsEmpty();
    }

    [Test]
    public async Task Speech_HandsTheSpeakersToThePlayer()
    {
        var player = new RecordingPlayer();
        var tts = new CloudTextToSpeech(new SilentVoice(), player, NullLogger<CloudTextToSpeech>.Instance);

        await tts.SpeakAsync("hello", new TextToSpeechOptions { OutputDevices = [Speaker] });

        await Assert.That(player.LastOptions).IsNotNull();
        await Assert.That(player.LastOptions!.PreferredOutputs).IsEquivalentTo(new[] { Speaker });
    }

    sealed class SilentRecognizer : ISpeechToTextProvider
    {
#pragma warning disable CS0067 // required by the interface; nothing goes wrong here
        public event EventHandler<SpeechRecognitionError>? Error;
#pragma warning restore CS0067

        public async IAsyncEnumerable<SpeechRecognitionResult> RecognizeAsync(Stream audioStream, SpeechRecognitionOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await Task.CompletedTask;
            yield break;
        }
    }

    sealed class RecordingSource : IAudioSource
    {
        public AudioCaptureOptions? LastOptions { get; private set; }

#pragma warning disable CS0067 // required by IAudioSource; no levels here
        public event EventHandler<double>? InputLevelChanged;
#pragma warning restore CS0067

        public Task<Stream> StartCaptureAsync(AudioCaptureOptions options, CancellationToken cancellationToken = default)
        {
            this.LastOptions = options;
            return Task.FromResult<Stream>(new MemoryStream());
        }

        public Task StopCaptureAsync() => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    sealed class SilentVoice : ITextToSpeechProvider
    {
        public Task<IReadOnlyList<VoiceInfo>> GetVoicesAsync(CultureInfo? culture = null, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<VoiceInfo>>([]);

        public Task<Stream> SynthesizeAsync(string text, TextToSpeechOptions? options = null, CancellationToken cancellationToken = default)
            => Task.FromResult<Stream>(new MemoryStream([1, 2, 3]));
    }

    sealed class RecordingPlayer : IAudioPlayer
    {
        public AudioPlaybackOptions? LastOptions { get; private set; }

        public Task<IAudioPlayback> StartAsync(Stream audioStream, CancellationToken cancellationToken = default)
            => this.StartAsync(audioStream, AudioPlaybackOptions.None, cancellationToken);

        public Task<IAudioPlayback> StartAsync(Stream audioStream, AudioPlaybackOptions options, CancellationToken cancellationToken = default)
        {
            this.LastOptions = options;
            return Task.FromResult<IAudioPlayback>(new DonePlayback());
        }

        public IReadOnlyList<IAudioPlayback> Active => [];
        public Task StopAsync() => Task.CompletedTask;
        public bool IsPlaying => false;
        public bool IsPlayerAnalysisSupported => false;
        public bool IsVolumeControlSupported => false;
        public float Volume { get; set; }

#pragma warning disable CS0067 // required by IAudioPlayer; nothing plays here
        public event EventHandler<double>? AudioLevelChanged;
        public event EventHandler<float>? VolumeChanged;
#pragma warning restore CS0067

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    sealed class DonePlayback : IAudioPlayback
    {
        public Guid Id { get; } = Guid.NewGuid();
        public string? Source => null;
        public bool IsPlaying => false;
        public Task Completion => Task.CompletedTask;
        public Task StopAsync() => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
