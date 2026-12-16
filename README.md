# Shiny.Speech &amp; Shiny.AiConversation

This repository is the home for two complementary library families:

- **Shiny.Speech** — Cross-platform speech services for .NET MAUI and Blazor WebAssembly: speech-to-text and text-to-speech with pluggable cloud providers. Audio capture and playback are provided by the standalone **Shiny.Audio** package (referenced automatically).
- **Shiny.Audio** — Cross-platform microphone capture (`IAudioSource`) and concurrent stream playback (`IAudioPlayer` / `IAudioPlayback`) with VU-level metering, a live mic-to-output **monitor** (`IAudioMonitor`), audio **route enumeration/selection** (`IAudioDevices`), WAV **recording** (`IAudioRecorder`), real-time capture **effects** (`AudioEffectChain` — pitch, echo, reverb, filters), and echo-cancelled **full-duplex voice** for calls (`IAudioDuplex`), all discoverable through one `IAudio` facade. Usable on its own; also the audio backbone for Shiny.Speech.
- **Shiny.AiConversation** — Session-based AI conversations over Microsoft.Extensions.AI: streamed replies, typed questions, persisted and resumable sessions, compaction, assistant memory and token/context tracking, with voice (wake word, push-to-talk, interruption, text-to-speech), a MAUI chat UI and a camera tool layered on top. AiConversation drives much of the real-world feature set (and bug surface) of the speech stack, which is why both live and ship from here together.

All packages share a single version, taken from the release tag: pushing a `v4.0.0` (or `v4.0.0-beta.1`) tag on `main` builds and publishes that version to NuGet. Branch and local builds produce `4.0.0-dev` packages that are never published.

👉 **[Try the live Blazor WebAssembly playground](https://shinyorg.github.io/speech/)** — speech-to-text, text-to-speech, and
the AI conversation loop running in the browser. Source: [`samples/BlazorSample`](samples/BlazorSample).

📚 **Documentation:** [Speech](https://shinylib.net/speech/) · [Audio](https://shinylib.net/audio/) · [AI Conversations](https://shinylib.net/aiconversation/)

## Libraries

| Package | Description | Targets |
|---------|-------------|---------|
| **Shiny.Audio** | Standalone audio capture (`IAudioSource`) + playback (`IAudioPlayer`) + live mic monitor (`IAudioMonitor`) + route enumeration (`IAudioDevices`) + WAV recording (`IAudioRecorder`) + real-time capture effects (`AudioEffectChain`) + full-duplex call audio (`IAudioDuplex`) behind the `IAudio` facade, with native platform implementations | net10.0-ios, net10.0-android, net10.0-windows, net10.0 (Browser/WASM) |
| **Shiny.Audio.Linux** | Linux backend for all four audio services over PulseAudio/PipeWire with an ALSA fallback. Ships separately because it carries a managed MP3 decoder (`NLayer`) — Linux has no system decoder to call | net10.0 |
| **Shiny.Speech** | Core STT/TTS interfaces + native platform implementations (references Shiny.Audio for capture/playback) | net10.0-ios, net10.0-android, net10.0-windows, net10.0 (Browser/WASM) |
| **Shiny.Speech.Cloud** | Cloud provider abstractions + `CloudSpeechToText` / `CloudTextToSpeech` implementations | net10.0 |
| **Shiny.Speech.Azure** | Azure AI Speech provider (STT + TTS) | net10.0 |
| **Shiny.Speech.ElevenLabs** | ElevenLabs provider (STT + TTS) | net10.0 |
| **Shiny.Speech.Typecast** | Typecast provider (TTS only, via the `typecast-csharp` SDK) | net10.0 |
| **Shiny.Speech.Whisper** | On-device, offline STT and audio-file transcription with Whisper (whisper.cpp) on macOS, Windows, Linux (incl. Raspberry Pi), iOS and Android, plus a model catalog and downloader — no cloud account, no network, no OS recognizer | net10.0 |
| **Shiny.Speech.Parakeet** | On-device, offline STT and transcription with NVIDIA Parakeet TDT: sherpa-onnx on macOS, Windows, Linux and Android, Core ML on the Neural Engine on iOS and Mac Catalyst. Much faster than Whisper at the same accuracy, for push-to-talk dictation, in 25 European languages; model catalog and downloader | net10.0, net10.0-ios, net10.0-maccatalyst |
| **Shiny.AiConversation** | `IAiSessionManager` / `IAiSession`: persisted, streaming AI sessions with typed questions and context tracking (no audio dependency) | net10.0 |
| **Shiny.AiConversation.Voice** | `IVoiceConversation`: push-to-talk, wake word, follow-up, interruption and sentence-streamed text-to-speech over Shiny.Speech | net10.0 |
| **Shiny.AiConversation.Maui** | `AiChatView` (a Shiny.Maui.Controls `ChatView` bound to a session) and `AiMemoryView` | net10.0 (MAUI) |
| **Shiny.AiConversation.AgUi** | AG-UI for sessions: `session.RunAgUiAsync(...)` runs a session as an AG-UI event stream (questions become interrupts, files become attachments), the `render_ui` tool lets the model draw A2UI surfaces, and `AddAgUiChatClient(url)` talks to a remote AG-UI agent | net10.0 |
| **Shiny.AiConversation.Maui.Camera** | The `use_camera` tool over Shiny's CameraView modal (`IMediaService`) | net10.0 (MAUI) |
| **Shiny.AiConversation.OpenAi** | Ready-made static OpenAI-compatible chat client provider | net10.0 |
| **Shiny.AiConversation.Maui.GithubCopilot** | MAUI GitHub Copilot provider (device-code OAuth, SecureStorage) | net10.0 (MAUI) |
| **Shiny.AiConversation.Stores.SqliteDocDb** | SQLite (Shiny.DocumentDb) session, message and memory stores with full-text search (renamed from `MessageStores.SqliteDocDb`) | net10.0 |

## Getting Started

### Native Platform Speech

Use the built-in OS speech engines — no cloud account needed. Works on MAUI (iOS, Android, Windows) and Blazor WebAssembly (via Web Speech API).

```csharp
builder
    .UseMauiApp<App>()
    .UseShiny(); // required — see note below

builder.Services.AddSpeechServices();
// Registers: ISpeechToTextService, ITextToSpeechService, IAudioSource, IAudioPlayer
// On Browser/WASM: auto-detected via OperatingSystem.IsBrowser()
```

> **`UseShiny()` is now required for native speech/audio.** Runtime permission handling (Android
> `RECORD_AUDIO`) and activity tracking are delegated to [Shiny.Core](https://shinylib.net)'s
> `AndroidPlatform` instead of a hand-rolled fragment. Add the `Shiny.Hosting.Maui` package and call
> `.UseShiny()` on the `MauiAppBuilder` so `AndroidPlatform` is registered and receives permission
> callbacks. This replaces the old self-contained `ActivityProvider`/`PermissionRequestFragment`.

> **`AccessState` now comes from `Shiny.Core`.** It lives in the `Shiny` namespace (it previously lived
> in `Shiny.Audio`). Because `Shiny` is a parent of `Shiny.Audio`/`Shiny.Speech`, most code needs no
> change; add `using Shiny;` only where you reference it outside those namespaces. `IAudioSource`,
> `IAudioPlayer`, and `PipeStream` remain in `Shiny.Audio` — add `using Shiny.Audio;` where you consume
> them. `AddSpeechServices()` still wires up capture + playback; to register audio on its own — including
> the live monitor (`IAudioMonitor`), route enumeration (`IAudioDevices`), recording (`IAudioRecorder`),
> and the `IAudio` facade — call `builder.Services.AddAudioServices();`.

### Azure AI Speech (Cloud)

```csharp
builder.Services.AddAzureSpeech("your-subscription-key", "your-region");
```

### ElevenLabs (Cloud)

```csharp
// Register both STT (Scribe) and TTS:
builder.Services.AddElevenLabsSpeech("your-api-key");

// Or pick one:
builder.Services.AddElevenLabsSpeechToText("your-api-key");
builder.Services.AddElevenLabsTextToSpeech("your-api-key");
```

### Typecast (Cloud, TTS only)

```csharp
builder.Services.AddTypecastSpeech("your-typecast-api-key");

// Or configure the model / default voice / audio format:
builder.Services.AddTypecastSpeech(new TypecastConfig
{
    ApiKey = "your-typecast-api-key",
    DefaultVoiceId = "<voice-id>",   // call ITextToSpeechService.GetVoicesAsync() to discover ids
    Model = TTSModel.SsfmV30
});
```

> Typecast has no fixed public default voice — set `DefaultVoiceId` (or pass a `VoiceInfo` per call via
> `TextToSpeechOptions.Voice`). Use `GetVoicesAsync()` to list the voice ids available to your account.

### Changing credentials at runtime

You configure providers exactly as above — but the config objects are **mutable singletons**, so you can
change the API key (or region / model / voice) at any time and the provider picks it up on its next call.
No re-registration required. Hold your config instance, or resolve it from DI:

```csharp
var config = new AzureSpeechConfig { SubscriptionKey = "initial-key", Region = "eastus" };
builder.Services.AddAzureSpeech(config);

// ...later, e.g. after the user pastes a new key in settings:
config.SubscriptionKey = "rotated-key";        // next Speak/recognize uses it

// Or resolve it from the container if you didn't keep a reference:
serviceProvider.GetRequiredService<TypecastConfig>().ApiKey = "new-key";
```

Providers that cache an SDK/HTTP client (ElevenLabs, Typecast) transparently rebuild it when the key
changes; Azure and OpenAI read the config on every call.

## Usage

### Text-to-Speech

```csharp
public class MyService(ITextToSpeechService tts)
{
    public async Task SpeakAsync()
    {
        await tts.SpeakAsync("Hello world!", new TextToSpeechOptions
        {
            SpeechRate = 1.2f,
            Pitch = 1.0f,
            Volume = 0.8f
        });
    }
}
```

### Emotion & Tone

Expressive TTS engines expose emotion in incompatible ways — ElevenLabs v3 reads inline audio tags
(`[excited]`) out of the text, Typecast takes an `emotion_preset` field, Azure uses SSML
`mstts:express-as`, and OpenAI takes a free-text `instructions` string. `SpeechTone` is the portable
form; every provider projects it onto whatever it actually supports, and providers with no
expressive control ignore it:

```csharp
await tts.SpeakAsync("We just shipped it.", new TextToSpeechOptions
{
    Tone = new SpeechTone
    {
        Emotion = SpeechEmotion.Excited,
        Intensity = 1.5f,                                    // Typecast emotion_intensity / Azure styledegree
        Instructions = "Sound like you're sharing good news." // OpenAI instructions
    }
});
```

Bracketed annotations in the text are handled too. Because only ElevenLabs' `eleven_v3` performs
them — every other engine, including older ElevenLabs models, reads them aloud verbatim — the
default `SpeechAnnotationHandling.Auto` promotes the first emotion tag to a `SpeechTone` and then
strips the tags for any provider that can't perform them:

```csharp
// Speaks the tags as direction on eleven_v3; everywhere else says "We just shipped it. Everything is live."
// with the closest available emotion applied.
await tts.SpeakAsync("[excited] We just shipped it. [laughs] Everything is live.");
```

That makes LLM-authored speech portable — let the model write tags and whatever provider is wired up
does the right thing. Use `AnnotationHandling = SpeechAnnotationHandling.Preserve` when the text
legitimately contains square brackets, or `Strip` to remove them unconditionally.

| Provider | Mechanism | Notes |
| --- | --- | --- |
| ElevenLabs | Inline audio tags | Only on `eleven_v3`; capabilities derive from `TextToSpeechModel`, so older models strip |
| Typecast | `emotion_preset` + `emotion_intensity` | Preset vocabulary is small, so the mapping is lossy; `TypecastConfig.Emotion` is the fallback |
| Azure | `mstts:express-as style` + `styledegree` | Style support is per-voice; unsupported styles render in the default delivery |
| OpenAI | `instructions` | Needs an instruction-aware model such as `gpt-4o-mini-tts` |
| iOS / Android / Windows / Browser | none | Annotations stripped, tone discarded |

Custom providers report what they support via `ITextToSpeechProvider.ToneCapabilities` (defaulting
to `SpeechToneCapabilities.None`) and call `SpeechAnnotations.Resolve(text, options, ToneCapabilities)`
to get back the text and tone to actually use.

### Playing Audio (`IAudioPlayer`)

`IAudioPlayer` plays a `Stream`, or — via `PlayAsync(string)` — a **remote URL or a local file path**.
You pass a plain URL/path; each platform resolves it natively, so you never build a platform-specific
file URI:

```csharp
public class Player(IAudioPlayer audioPlayer)
{
    public Task PlayRemote() => audioPlayer.PlayAsync("https://example.com/clip.mp3");
    public Task PlayLocal()  => audioPlayer.PlayAsync(Path.Combine(FileSystem.AppDataDirectory, "chime.mp3"));
    public Task PlayStream(Stream mp3) => audioPlayer.PlayAsync(mp3);
}
```

An absolute `http`/`https` value is treated as a remote source (progressively streamed on Android,
Windows, and Browser; buffered on Apple); anything else is treated as a local file path. In the
browser, a local path means an app-relative URL (there is no device file system).

**Clips play concurrently.** Starting one does not stop the others, so background music, a sound
effect and a voice line can overlap. `StartAsync` hands back an `IAudioPlayback` you can stop on its
own — `StopAsync()` on the player stops everything:

```csharp
public class Mixer(IAudioPlayer audioPlayer)
{
    IAudioPlayback? music;

    public async Task StartMusic()
        => this.music = await audioPlayer.StartAsync("https://example.com/theme.mp3");

    // Overlaps the music instead of interrupting it
    public Task Ping() => audioPlayer.PlayAsync(Path.Combine(FileSystem.AppDataDirectory, "ping.mp3"));

    public Task FadeOutMusic() => this.music?.StopAsync() ?? Task.CompletedTask;   // effects keep playing
    public Task Silence() => audioPlayer.StopAsync();                              // everything stops
}
```

`PlayAsync` is just `StartAsync` plus a wait on `IAudioPlayback.Completion`; a `CancellationToken`
passed to either one stops that clip and nothing else. `IAudioPlayer.Active` lists what is playing
right now.

### VU Meters (Audio Levels)

Both directions are metered, on the same normalized `0.0`–`1.0` scale (dBFS mapped from a -50 dB
noise floor, so voice actually moves the bar).

**Outgoing — playback / TTS.** `ITextToSpeechService` and `IAudioPlayer` raise `AudioLevelChanged`
while audio is playing. Gate UI on `IsPlayerAnalysisSupported`.

```csharp
if (tts.IsPlayerAnalysisSupported)
    tts.AudioLevelChanged += (s, level) =>
        MainThread.BeginInvokeOnMainThread(() => SpeakingBar.Progress = level);
```

**Incoming — microphone.** `ISpeechToTextService` raises `InputLevelChanged` while listening — gate
UI on `IsInputAnalysisSupported`. The lower-level `IAudioSource.InputLevelChanged` (raw capture) and
`IAudioMonitor.InputLevelChanged` (live mic-to-output) emit the same signal.

```csharp
if (stt.IsInputAnalysisSupported)
    stt.InputLevelChanged += (s, level) =>
        MainThread.BeginInvokeOnMainThread(() => ListeningBar.Progress = level);
```

| Surface | iOS / macOS | Android | Windows | Browser | Linux |
|---|---|---|---|---|---|
| Native `ITextToSpeechService` | ✅ | ✅ | ❌ | ❌ | n/a |
| Cloud `ITextToSpeechService` (Azure / OpenAI / ElevenLabs / custom) | ✅ | ✅ | ❌ | ❌ | ✅ |
| `IAudioPlayer` (generic playback) | ✅ | ✅ | ❌ | ❌ | ✅ |
| Cloud `ISpeechToTextService` (Azure / OpenAI / ElevenLabs / custom) | ✅ | ✅ | ✅ | ✅ | ✅ |
| Native `ISpeechToTextService` | ✅ | ✅ | ❌ | ❌ | n/a |
| On-device `ISpeechToTextService` + file transcription (Whisper) | ✅ | ✅ | ✅ | ❌ | ✅ |
| On-device `ISpeechToTextService` + transcription (Parakeet) | ✅ (iOS / Mac Catalyst 17+: Core ML) | ✅ | ✅ | ❌ | ✅ |
| `IAudioSource` (raw capture) | ✅ | ✅ | ✅ | ✅ | ✅ |
| `IAudioMonitor` (live monitor) | ✅ | ✅ | n/a | n/a | ✅ |

Cloud recognition meters the `IAudioSource` feeding the provider, so it works everywhere. Native
recognition depends on the platform: Apple taps the recognizer's own input node, Android reports the
`SpeechRecognizer` RMS callback, while Windows' and the browser's recognizers own the mic and expose
no level at all. Linux has no OS speech engine to wrap, so there is no native STT/TTS there at all —
but every cloud provider works, `Shiny.Speech.Whisper` covers offline recognition, and playback
metering is supported because the Linux player decodes to PCM in managed code and sees every sample.

On Apple platforms, native TTS routes `AVSpeechSynthesizer` through `AVAudioEngine` +
`AVAudioPlayerNode` so audio levels can be tapped. The engine is created lazily on first speak and
kept warm across utterances — only the first utterance pays ~50–150 ms additional startup.

Levels are raised off the UI thread and throttled to ~20/sec on the capture side; marshal before
binding. Reset your bound value to `0` when playback/listening ends so the meter drains.

### Volume

`IAudioPlayer` exposes `Volume` (the device media volume, normalized `0.0`–`1.0`), a
`VolumeChanged` event, and `IsVolumeControlSupported`. **Reading works on every platform; setting is
platform-limited** — always guard a set with `IsVolumeControlSupported`.

```csharp
// Read anywhere
var level = player.Volume;

// Set only where supported (throws NotSupportedException on iOS / Mac Catalyst)
if (player.IsVolumeControlSupported)
    player.Volume = 0.5f;

// Observe changes: hardware buttons, the OS volume UI, or a successful set
player.VolumeChanged += (_, v) =>
    MainThread.BeginInvokeOnMainThread(() => MyVolumeSlider.Value = v);
```

| Platform | Read | Set | `VolumeChanged` source | Backing API |
|---|---|---|---|---|
| Android | ✅ | ✅ | System settings observer | `AudioManager` `STREAM_MUSIC` |
| Windows | ✅ | ✅ | Endpoint volume callback | WASAPI `IAudioEndpointVolume` (default render endpoint) |
| macOS | ✅ | ✅ * | CoreAudio property listener | HAL virtual main volume of the default output device |
| iOS / Mac Catalyst | ✅ | ❌ | KVO on `outputVolume` | `AVAudioSession.OutputVolume` (read-only) |
| Browser (WASM) | ✅ | ✅ | Echoed on set | `HTMLAudioElement.volume` (app-local, **not** the OS volume) |
| Linux (PulseAudio / PipeWire) | ✅ | ✅ | Server subscription | Default sink volume via `pa_context_set_sink_volume_by_name` |
| Linux (ALSA fallback) | ✅ † | ❌ | n/a | n/a — binding `snd_mixer` isn't worth it for the fallback path |

\* macOS is settable when the current default output device exposes a settable virtual main volume
(most built-in / USB devices do; some HDMI / aggregate devices don't) — this is reflected by
`IsVolumeControlSupported`.

† On the ALSA fallback `Volume` reads back the last value set in-process (defaulting to `1.0`) rather
than a real device level, and `IsVolumeControlSupported` is `false` so the setter throws. Check it
before assigning, as on iOS.

On device platforms `Volume` is the **system media volume** the hardware buttons control, independent
of any per-request TTS volume. On iOS / Mac Catalyst there is no supported OS API to change the system
volume, so the setter throws — let the user adjust it via the hardware buttons or an `MPVolumeView`.
Browsers sandbox the OS volume, so there `Volume` is the app's own media-element volume (settable, and
it persists across plays).

### Capture Effects & Recording

`Shiny.Audio` can apply real-time DSP to the microphone and record the result to a WAV file. Effects
are pure managed code running on the normalized 16 kHz mono PCM every platform already produces, so
they behave identically on iOS, Android, Windows, Linux and the browser — including pitch shift,
which no platform offers natively on capture.

#### Controlling effects live

An effect is an object you own. Build a chain, hand it to the session, then keep the reference and
mutate it — every change is picked up on the next audio buffer.

```csharp
using Shiny.Audio;

var chain = new AudioEffectChain();
var pitch = chain.Add(new PitchShiftEffect { Semitones = 0 });
var echo  = chain.Add(new EchoEffect { DelayMs = 250, Mix = 0.35f, Enabled = false });

var stream = await audio.Source.StartCaptureAsync(new AudioCaptureOptions { Effects = chain });

// ...all of this applies mid-capture, from any thread:
pitch.Semitones = 5;        // change a value
echo.Enabled = true;        // switch one effect on
chain.Enabled = false;      // master bypass
```

There are three levels of on/off — `chain.Enabled`, `effect.Enabled`, and each effect's `Mix` — and
every numeric parameter is live-settable. Parameters are ramped and bypass is crossfaded, so moving a
slider or flipping a switch during a take doesn't click.

| Effect | Key parameters |
| --- | --- |
| `GainEffect` | `Gain`, `GainDb` |
| `NoiseGateEffect` | `ThresholdDb`, `AttackMs`, `ReleaseMs` |
| `BiquadFilterEffect` | `Type` (LowPass/HighPass/BandPass/Notch), `Frequency`, `Q` |
| `DistortionEffect` | `Drive`, `Mix` |
| `RingModEffect` | `Frequency`, `Mix` — the robot voice |
| `EchoEffect` | `DelayMs`, `Feedback`, `Mix` |
| `ChorusEffect` | `RateHz`, `DepthMs`, `Mix`, `Feedback` |
| `ReverbEffect` | `RoomSize`, `Damping`, `Mix` |
| `PitchShiftEffect` | `Semitones` (±24) |

`AudioEffectPresets.Create(AudioEffectPreset.Robot)` builds ready-made chains — `Robot`, `Chipmunk`,
`DeepVoice`, `Cathedral`, `Telephone`, `Megaphone`, `Ensemble` — which are ordinary chains you can
keep adjusting.

> **Never put effects on audio bound for speech recognition.** Pitch, reverb and the rest destroy
> recognition and wake-word accuracy. This is the same hazard `AudioProcessingOptions.Analysis`
> warns about, one step worse.

#### Recording

`IAudioRecorder` owns the capture session and the drain loop, and writes 16 kHz mono PCM16 WAV.

```csharp
var recorder = audio.Recorder;
if (await recorder.RequestAccess() != AccessState.Available)
    return;

recorder.InputLevelChanged += (_, level) => { /* meter reflects the recorded signal */ };

await recorder.StartAsync(new AudioRecordingOptions
{
    Path = null,                    // null → timestamped file under the app's local data dir
    Mode = AudioRecordMode.Both,    // Wet (default) | Dry | Both
    Effects = chain
});

// ... adjust the chain live while it records ...

var recording = await recorder.StopAsync();   // null if nothing was captured
Console.WriteLine($"{recording!.Duration} → {recording.Path} (dry: {recording.DryPath})");
```

`Mode` decides what is written: `Wet` is the processed take, `Dry` is the untouched microphone, and
`Both` writes two files so you can compare them. Recording always captures dry from the source and
applies the chain in the recorder's own loop — which is what makes `Both` possible without splitting
the capture stream.

Because `Dry` keeps the clean take, you can re-render it later with different settings instead of
asking anyone to perform it again:

```csharp
AudioEffectProcessor.ProcessFile(recording.DryPath!, "take-cathedral.wav",
    AudioEffectPresets.Create(AudioEffectPreset.Cathedral));
```

`WavWriter` and `WavReader` are public if you want to stream PCM to and from WAV yourself.

> **Format:** WAV/PCM16 only. AAC/MP3 would need a native encoder per platform (and Linux has none),
> so it is deliberately out of scope.

#### Latency and cost

Everything except pitch shift is cheap enough to be irrelevant at 16 kHz mono — fine on a Raspberry
Pi. `PitchShiftEffect` adds up to one window (~50 ms) of latency, and beyond roughly ±7 semitones a
voice starts to sound obviously processed. Reverb and pitch on a narrowband mono mic sound thinner
than they would on full-bandwidth stereo: these are voice effects, not mastering tools.

### Microphone Monitor & Routes (`IAudio`)

Inject the single `IAudio` facade to reach the whole audio surface — `Player`, `Source`, `Monitor`,
`Devices`, `Recorder`, `Duplex` — or keep injecting the focused interfaces directly. `IAudioMonitor` routes the mic straight
to the current output in near-real-time (a PA / "talk over a Bluetooth speaker"); `IAudioDevices`
reports which routes are active.

```csharp
using Shiny.Audio;
using Shiny; // AccessState

public class PaController(IAudio audio)
{
    public async Task Start()
    {
        if (await audio.Monitor.RequestAccess() != AccessState.Available)
            return;

        audio.Monitor.InputLevelChanged += (_, level) => { /* drive a VU bar */ };

        // No Processing → routes to a Bluetooth A2DP speaker (phone mic + BT output).
        await audio.Monitor.Start(new AudioMonitorOptions { Gain = 1.0 });
    }

    // Display where audio is flowing (e.g. "JBL Flip · BluetoothA2dp").
    public string Output => $"{audio.Devices.CurrentOutput?.Name} · {audio.Devices.CurrentOutput?.Type}";

    public Task Stop() => audio.Monitor.Stop();
}
```

`IAudioMonitor` is implemented on **iOS/Mac Catalyst and Android**, and `IAudioDevices` on **iOS/Mac
Catalyst, macOS, Android and Windows** (Linux registers both through `AddLinuxAudio()`); the facade
throws `PlatformNotSupportedException` if you touch them elsewhere.

#### Recording from a chosen microphone

Hand any input from `GetInputs()` to the capture or the recording; `null` (the default) is the
system's default input, which `CurrentInput` reports. A microphone unplugged since it was listed falls
back to the default rather than failing.

```csharp
var mic = audio.Devices.GetInputs().First(x => x.Type == AudioDeviceType.Usb);

await recorder.StartAsync(new AudioRecordingOptions { InputDevice = mic });
var stream = await audio.Source.StartCaptureAsync(new AudioCaptureOptions { InputDevice = mic });
```

It is honoured on macOS, Windows and Linux; on iOS/Mac Catalyst and Android it becomes the preferred
input, and the route follows.

`InputDevices` takes several in order of preference: the first one connected when capture starts is
used, the default when none is. It wins over `InputDevice` when it has any entry; `InputDevice` is a
one-item list. `AudioDevicePreference` is the rule, the same on every platform.

```csharp
await recorder.StartAsync(new AudioRecordingOptions { InputDevices = [usbMic, headset] });
```

#### Playing to a chosen speaker

`GetOutputs()` lists the speakers (macOS, Windows, Linux and Android; iOS and Mac Catalyst only the
current route). `AudioPlaybackOptions.OutputDevices` plays a clip to the first of them connected, else
the default: macOS through `AVAudioPlayer.CurrentDevice`, Windows `MediaPlayer.AudioDevice`, Android 9+
the player's preferred device, Linux the sink by name. iOS and Mac Catalyst follow the session's route,
and the browser ignores it.

```csharp
await player.PlayAsync(stream, new AudioPlaybackOptions { OutputDevices = [usbSpeaker] });
```

#### Classifying the route

`AudioDevice.Type` normalizes the OS route into `AudioDeviceType` — including wired: `WiredHeadphones`
(output only) and `WiredHeadset` (output **plus** mic). Rather than matching every variant by hand, use
the classification helpers:

```csharp
var output = audio.Devices.CurrentOutput;

if (output?.IsWired() == true)      { /* 3.5mm jack, Lightning, or USB-C */ }
if (output?.IsBluetooth() == true)  { /* HFP/SCO or A2DP */ }
if (output?.IsBuiltIn() == true)    { /* phone speaker or earpiece — nothing attached */ }

// "Is audio private to the user?" — e.g. before speaking a TTS response out loud.
if (output?.IsHeadphones() == true)
    await audio.Player.Play(reply);

// Will capture come from the accessory, or fall back to the phone mic?
var accessoryMic = output?.HasMicrophone() == true;
```

Each helper also exists on `AudioDeviceType` directly. Subscribe to `IAudioDevices.Changed` to react to
plug/unplug — it fires on both platforms (iOS route-change notification, Android device callback).

- **`IsWired()` includes `Usb`.** On handsets with no 3.5mm jack the wired option *is* USB-C, and neither
  platform reports those as a `Wired*` type (Android says `UsbHeadset`/`UsbDevice`, iOS says
  `PortUsbAudio`). The trade-off: a USB audio interface or DAC also answers true. Use `IsHeadphones()`
  when you specifically mean something worn on the head, accepting that it misses USB-C earbuds.
- **Bluetooth can't be narrowed.** A paired A2DP route is equally a set of earbuds or a room speaker;
  no platform API distinguishes them, so `IsHeadphones()` counts all Bluetooth as private.

- **Bluetooth speaker vs. echo cancellation (iOS):** enabling `AudioProcessingOptions` forces Bluetooth
  onto the low-quality HFP call profile, so a Bluetooth *speaker* (A2DP) drops back to the phone. Leave
  processing **off** to reach a BT speaker; turn it on only for phone-speaker output where feedback is a
  problem. **AirPlay/HomePod is not supported for a live mic** — use Bluetooth for a wireless PA.
- **Device selection is Android-first:** Android enumerates/selects both input and output; iOS can
  select the input but treats **output as observe-only** (AirPlay/Bluetooth output routing is owned by
  the system picker). Use `CurrentInput`/`CurrentOutput` as a **display** property everywhere.

See the **Microphone** tab in the MAUI sample for a full page.

### Full-Duplex Voice for Calls (`IAudioDuplex`)

`IAudioDuplex` runs microphone capture and live PCM playback on **one** voice-processing session, so
the platform's echo canceller removes what the speaker plays from what the mic hears. Use it for a
phone / FaceTime-style call where PCM frames arrive from the network every ~20 ms and must play
straight away. `IAudioSource` plus `IAudioPlayer` can't do this: two sessions can't cancel each
other's echo, and `IAudioPlayer.StartAsync(Stream)` is built for clips (Apple buffers the whole stream,
Android copies it to a file first).

```csharp
using Shiny.Audio;

public class CallAudio(IAudio audio)   // or inject IAudioDuplex directly
{
    IAudioDuplexSession? session;

    public async Task Start(INetworkPipe pipe, CancellationToken ct)
    {
        if (await audio.Duplex.RequestAccess() != AccessState.Available)
            return;

        session = await audio.Duplex.StartAsync(new AudioDuplexOptions
        {
            SampleRate = 16000,      // or 8000 for narrow links
            Speakerphone = true      // loudspeaker rather than the earpiece
        }, ct);

        // Mic → network: one 20 ms PCM16 mono frame per item, already echo-cancelled.
        _ = Task.Run(async () =>
        {
            await foreach (var frame in session.Captured.ReadAllAsync(ct))
                await pipe.Send(frame, ct);
        }, ct);

        // Network → speaker: hand over whatever arrives; it's jitter-buffered.
        pipe.Received += pcm => session.Play(pcm.Span);
    }

    public void ToggleSpeaker() => session!.Speakerphone = !session.Speakerphone;   // applies live

    // Pick a mic from audio.Devices.GetInputs(); null goes back to the system default. Applies live.
    public void UseMic(AudioDevice? mic) => session!.InputDevice = mic;

    public Task Stop() => session?.StopAsync() ?? Task.CompletedTask;               // restores the audio session
}
```

| `AudioDuplexOptions` | Default | |
|---|---|---|
| `SampleRate` | `16000` | `8000` or `16000`, both directions |
| `Processing` | `VoiceChat` | AEC + NS + AGC. Null / nothing enabled = no echo cancellation |
| `Speakerphone` | `true` | Loudspeaker rather than the earpiece (a headset still wins) |
| `InputDevice` | `null` | The mic, from `IAudioDevices.GetInputs()`. Null = the system default. Changeable live via `IAudioDuplexSession.InputDevice` |
| `FrameDuration` | 20 ms | Size of each `Captured` item, whole ms 10–100 |
| `PlaybackLatency` | 60 ms | Jitter-buffer target: playback waits for this much, and re-primes after an underrun |
| `MaxPlaybackLatency` | 200 ms | When more is queued, the oldest audio is dropped back to `PlaybackLatency` |

How the playback queue behaves:
- **`Play` is thread-safe and never blocks.** Any length; gaps (late or lost packets) play as silence.
- **Priming:** nothing plays until about `PlaybackLatency` is queued; after the queue runs dry it primes
  again, so one late packet doesn't turn into a stutter on every frame after it.
- **Overflow:** a burst that takes the queue past `MaxPlaybackLatency` drops the oldest audio back to
  `PlaybackLatency`, so delay can't build up over a call. `Buffered` reports what's queued.
- **`Captured` is bounded** (about a second). A reader that falls behind loses the oldest frames.

Choosing the microphone (`InputDevice`):
- **Set it live.** `session.InputDevice = mic` switches without stopping the call; `null` goes back to
  the default. An output device throws `ArgumentException`. A mic that isn't connected falls back to the
  default, and `InputDevice` then reads `null`.
- **A headset's mic and speaker move together** (iOS, Mac Catalyst, Android): choosing a Bluetooth, wired
  or USB headset mic routes the call's audio to that headset too, and `Speakerphone` has no effect while
  it's chosen. Choosing the **built-in** mic while a headset is connected takes the call off the headset,
  to the loudspeaker or earpiece per `Speakerphone`. With `null`, a connected headset wins as before.
- **`InputDeviceChanged`** fires when the platform changes it underneath you: the chosen mic was
  unplugged or disconnected, the session is back on the default, and `InputDevice` reads `null`. It
  isn't raised for your own sets.

| Platform | How |
|---|---|
| iOS / Mac Catalyst | `AVAudioSession` `PlayAndRecord` + `VoiceChat` mode (`DefaultToSpeaker` for speakerphone, HFP Bluetooth when `AllowBluetooth`), one `AVAudioEngine` with voice processing on its input node, an `AVAudioConverter` tap and an `AVAudioPlayerNode` fed from the jitter buffer. Rebuilds itself on a route change. `InputDevice` is the session's preferred input (`SetPreferredInput`); the route change it causes rebuilds the engine, so expect a short blip |
| macOS | The same engine, without `AVAudioSession`; `Speakerphone` has no effect. `InputDevice` points the voice-processing unit at that CoreAudio device; switching live restarts the engine (a gap of a few tens of ms, queued playback kept). Only the input changes: macOS output is a separate device |
| Android | `AudioRecord` (`VOICE_COMMUNICATION`) + streaming `AudioTrack` (`USAGE_VOICE_COMMUNICATION`) on one audio session, `AcousticEchoCanceler` / `NoiseSuppressor` / `AutomaticGainControl` when the device has them, `MODE_IN_COMMUNICATION` and transient audio focus while running. Speakerphone through `setCommunicationDevice` (API 31+) or `setSpeakerphoneOn` below it. `InputDevice` is the record's `setPreferredDevice`, switched in place, and steers the communication device as above. Below API 31 the duplex doesn't start a Bluetooth SCO link, so a Bluetooth headset mic may not be reachable there. Needs `MODIFY_AUDIO_SETTINGS` in the manifest |
| Windows, Linux, Browser | Not registered: `IAudio.Duplex` throws `PlatformNotSupportedException` |

- **One session at a time.** A second `StartAsync` while one is running throws `InvalidOperationException`.
- **Stop restores** the audio session category / mode (Apple) or audio mode, routing and focus (Android)
  that the session changed. Disposing the session stops it.
- Echo-cancellation quality is the platform's and the device's: it's very good on iPhones and varies
  across Android hardware. Without processing, use a headset.

### Speech-to-Text

The `ISpeechToTextService` uses a Start/Stop model with events, allowing multiple consumers to observe recognition results simultaneously.

```csharp
public class MyService(ISpeechToTextService stt) : IDisposable
{
    public async Task StartListeningAsync()
    {
        var access = await stt.RequestAccess();
        if (access != AccessState.Available)
            return;

        // Subscribe to events
        stt.ResultReceived += OnResult;
        stt.KeywordHeard += OnKeyword;
        stt.Error += OnError;

        // Start listening (throws if already listening)
        await stt.Start(new SpeechRecognitionOptions
        {
            Culture = CultureInfo.GetCultureInfo("en-US"),
            SilenceTimeout = TimeSpan.FromSeconds(3),
            Keywords = ["Yes", "No", "Maybe"]
        });
    }

    public async Task StopListeningAsync()
    {
        await stt.Stop(); // no-op if not listening
        stt.ResultReceived -= OnResult;
        stt.KeywordHeard -= OnKeyword;
        stt.Error -= OnError;
    }

    void OnResult(object? sender, SpeechRecognitionResult result)
        => Console.WriteLine($"[{(result.IsFinal ? "FINAL" : "partial")}] {result.Text}");

    void OnKeyword(object? sender, string keyword)
        => Console.WriteLine($"Keyword detected: {keyword}");

    void OnError(object? sender, SpeechRecognitionError error)
        => Console.WriteLine($"Error: {error.Message}");

    public void Dispose() => StopListeningAsync().GetAwaiter().GetResult();
}
```

#### Continuous sessions and recovery

`Start()` opens the microphone and keeps it open. Both native recognizers are single-utterance
underneath, so the service re-arms them for you after every final result — you start once and stay
listening until you call `Stop()`.

Transient failures in that loop (the mic taken by another capture, a busy recognizer, a dropped
network round trip) no longer end the session. The service reports them through `Error` and re-arms
behind a backoff — 250ms, then doubling to a 4 second ceiling — resetting the moment a result comes
back. After `SpeechRetryPolicy.MaxConsecutiveFailures` (5) failures in a row it stops the session
rather than looping, so `IsListening` never reports `true` for a session that has quietly died.
Errors that retrying cannot fix — a missing permission, an unsupported language — stop immediately.

#### On-device recognition

`PreferOnDevice` asks for recognition with no network round trip and no session length cap, which is
what long continuous sessions and offline use want:

```csharp
await stt.Start(new SpeechRecognitionOptions { PreferOnDevice = true });
```

It is best-effort on every platform. iOS sets `RequiresOnDeviceRecognition` when the locale supports
it; Android uses the on-device recognizer when the device has one installed (API 31+) and otherwise
falls back to the system recognizer with the offline hint set. A device without local recognition
stays on the network path rather than failing.

### Voice Processing (Noise Suppression & Echo Cancellation)

Microphone capture can request platform voice-processing effects to strip background noise and,
critically, to **cancel your text-to-speech output from the mic** so it isn't re-captured while the
mic is open (barge-in). Configure it via `AudioProcessingOptions` — either directly on
`IAudioSource.StartCaptureAsync(...)` or through `SpeechRecognitionOptions.AudioProcessing`, which is
honored wherever the capture belongs to Shiny: every cloud provider (they record through
`IAudioSource`) and the **native iOS / Mac Catalyst / macOS recognizer**, which owns its own
`AVAudioEngine`. Leaving it `null` keeps the default those paths have always used — the full
`VoiceChat` chain — rather than raw capture.

> **Ignored on Android.** Recognition there runs in the platform's own out-of-process
> `SpeechRecognizer` service, which opens the microphone itself and exposes no voice-processing
> controls, so there is no capture session to apply this to. Setting it logs a warning. Use a cloud
> provider if the recognition path needs these effects on Android.

```csharp
await stt.Start(new SpeechRecognitionOptions
{
    Culture = CultureInfo.GetCultureInfo("en-US"),
    AudioProcessing = AudioProcessingOptions.VoiceChat   // AEC + noise suppression + AGC
});

// or, capturing raw audio directly:
var stream = await audioSource.StartCaptureAsync(new AudioProcessingOptions
{
    EchoCancellation = true,      // subtracts speaker/TTS output from the mic signal
    NoiseSuppression = true,      // attenuates steady background noise
    AutomaticGainControl = true   // normalizes capture level
});

// capture for a *model* (speaker recognition, wake words) rather than a listener:
var raw = await audioSource.StartCaptureAsync(AudioProcessingOptions.Analysis);
```

`AudioProcessingOptions.Analysis` is `None` plus `AllowBluetooth = false`, and it matters whenever the
audio feeds an embedding model. The effects above are adaptive and exist to normalize away speaker and
channel characteristics — the very thing such a model measures — so two recordings of one person come
back different; and a Bluetooth mic runs over HFP at 8 kHz narrowband, which quietly makes the captured
bandwidth depend on what is paired. On iOS/Mac Catalyst, requesting no effects puts the session in
`Measurement` mode (minimum system input processing) rather than `VoiceChat`.

Each flag is **best-effort** and maps to native voice processing:

| Effect | iOS / macOS | Android | Windows | Browser |
|---|---|---|---|---|
| Echo Cancellation | ✅ Voice-Processing I/O | ✅ `AcousticEchoCanceler` + VoiceCommunication | ⚠️ best-effort (Communications pipeline) | ✅ WebRTC AEC3 |
| Noise Suppression | ✅ (bundled) | ✅ `NoiseSuppressor` | ⚠️ best-effort | ✅ |
| Automatic Gain Control | ✅ (bundled) | ✅ `AutomaticGainControl` | ⚠️ best-effort | ✅ |

Notes:
- **Apple** bundles all three into a single Voice-Processing I/O unit — enabling any flag enables the whole chain (they can't be toggled independently).
- **Android** effect availability is device/driver dependent; unavailable effects are skipped. Requesting echo cancellation also routes capture through `VoiceCommunication`.
- **Windows** `AudioGraph` exposes no per-effect control; requesting any effect selects the `Communications` capture category, which engages driver-provided AEC/NS when present.
- These are **OS/hardware** cancellers referencing the real speaker feed, so any device audio (not just library-played TTS) is cancelled.
- **Native on-device** `ISpeechToTextService` implementations manage their own microphone and are unaffected by this setting — it applies to `IAudioSource` capture (cloud providers, raw capture).

### Extension Methods (Convenience)

```csharp
// Simple: wait for silence (starts and stops automatically)
var text = await stt.ListenUntilSilence(cancellationToken: ct);

// Wake word: "Hey Computer, do something" → returns "do something"
var command = await stt.StatementAfterKeyword(["Hey Computer"], cancellationToken: ct);

// Wait for a specific keyword (with optional timeout)
var answer = await stt.WaitListenForKeywords(["Yes", "No"], timeout: TimeSpan.FromSeconds(30), cancellationToken: ct);

// Continuous keyword stream
await foreach (var keyword in stt.ListenForKeywords(["Up", "Down", "Left", "Right"], cancellationToken: ct))
{
    Console.WriteLine($"Direction: {keyword}");
}
```

## Custom Cloud Provider

Implement `ISpeechToTextProvider` and/or `ITextToSpeechProvider` from `Shiny.Speech.Cloud`:

```csharp
public class MyCloudSttProvider : ISpeechToTextProvider
{
    public event EventHandler<SpeechRecognitionError>? Error;

    public async IAsyncEnumerable<SpeechRecognitionResult> RecognizeAsync(
        Stream audioStream,
        SpeechRecognitionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        // Read PCM audio from audioStream (16kHz, 16-bit, mono)
        // Yield recognition results...

        // For continuous recognition, surface non-fatal errors (e.g. a transient
        // network blip between chunked requests) without aborting the session:
        // Error?.Invoke(this, new SpeechRecognitionError("network blip", ex));
    }
}

// Register:
builder.Services.AddCloudSpeechToText<MyCloudSttProvider>();
```

`CloudSpeechToText` subscribes to the provider's `Error` event and forwards it to the service-level `ISpeechToTextService.Error`, so app code only needs to wire one handler.

## Platform Requirements

| Platform | STT | TTS | Audio Capture | Audio Playback |
|----------|-----|-----|---------------|----------------|
| iOS 15+ (incl. CarPlay) | SFSpeechRecognizer | AVSpeechSynthesizer | AVAudioEngine | AVAudioPlayer |
| Android 26+ | SpeechRecognizer | Android TTS | AudioRecord | MediaPlayer |
| Windows 10 19041+ | Windows.Media.SpeechRecognition | Windows.Media.SpeechSynthesis | AudioGraph | MediaPlayer |
| Browser (WASM) | Web Speech API (`SpeechRecognition`) | Web Speech API (`SpeechSynthesis`) | Web Audio API (`getUserMedia` + `ScriptProcessorNode`) | HTML5 `Audio` |
| Linux (`Shiny.Audio.Linux`) | Whisper on-device (`Shiny.Speech.Whisper`) or any cloud provider | ❌ native — use a cloud provider | PulseAudio / PipeWire (`pa_simple`), ALSA fallback | PulseAudio / PipeWire (`pa_simple`), ALSA fallback |

### CarPlay and audio route changes (iOS)

The native recognizer (`SFSpeechRecognizer`) and `AppleAudioSource` (the capture behind every cloud
provider) restart themselves when the audio route changes (CarPlay connecting, a headset, Bluetooth
HFP) and when an interruption ends (a phone call, Siri, a CarPlay navigation prompt). Before, the
engine stopped and the mic went silent while `IsListening` stayed `true`. If the restart fails,
the native recognizer raises `Error` and stops instead of staying open over a dead mic.

For a CarPlay voice app:

- Add `audio` to `UIBackgroundModes`. With the phone locked, CarPlay apps run in the background, and
  iOS refuses to start recording there without it (the input format reads 0 Hz, now reported as an
  `InvalidOperationException` instead of a native crash).
- Set `DeactivateAudioSessionOnStop = false` on `SpeechRecognitionOptions` when recognition stops and
  starts every turn. Deactivating the session after each utterance makes the car switch audio sources
  back and forth, and cuts off speech the app is still playing. Deactivate it yourself when the
  conversation ends.
- With `PlayAndRecord` active, the car's microphone and speakers are the route; nothing else is needed.

```csharp
await stt.Start(new SpeechRecognitionOptions
{
    DeactivateAudioSessionOnStop = false   // keep the CarPlay route between turns
});
```

### Choosing the microphone and the speaker

`SpeechRecognitionOptions.InputDevices` takes microphones from `IAudioDevices.GetInputs()` (register it with
`AddAudioDevices()`) in order of preference: the first one connected when recognition starts is used, the default
when none is. Every cloud provider captures from it, and so does the native macOS recognizer (on iOS and Mac Catalyst
it is the session's preferred input). The Android, Windows and browser recognizers open the microphone themselves
and always listen to the default; use a cloud provider there.

`TextToSpeechOptions.OutputDevices` does the same for speakers from `GetOutputs()`. Every cloud voice plays through
`IAudioPlayer` with them (see *Playing to a chosen speaker*), the native macOS synthesizer points its engine's
output at the device, and the native Windows synthesizer sets its `MediaPlayer.AudioDevice`. iOS and Mac Catalyst
follow the session's route; Android's `TextToSpeech` and the browser ignore it.

```csharp
var mics = devices.GetInputs().Where(d => d.Type == AudioDeviceType.Usb).ToList();
await stt.Start(new SpeechRecognitionOptions { InputDevices = mics });

var speakers = devices.GetOutputs().Where(d => d.Type == AudioDeviceType.Usb).ToList();
await tts.SpeakAsync("Hello", new TextToSpeechOptions { OutputDevices = speakers });
```

### Linux

Linux support lives in a separate **`Shiny.Audio.Linux`** package. It provides all four audio
services — capture, playback, device enumeration and live mic monitoring — over PulseAudio/PipeWire,
falling back to ALSA where no sound server is running (headless boxes, minimal containers, Raspberry
Pi images).

```csharp
using Shiny;

// Call this BEFORE AddSpeechServices() / AddCloudSpeechToText<T>() — those use TryAdd,
// so whatever is registered first wins. It is a no-op when not running on Linux, so it
// is safe to leave in shared startup code.
builder.Services.AddLinuxAudio();

builder.Services.AddCloudSpeechToText<AzureSpeechToTextProvider>();
builder.Services.AddCloudTextToSpeech<AzureTextToSpeechProvider>();
```

**There is no native Linux STT/TTS** — Linux has no OS speech engine to wrap the way iOS, Android and
Windows do, so `AddSpeechToText()` / `AddTextToSpeech()` register nothing there. Use any of the cloud
providers (Azure, OpenAI, ElevenLabs, Typecast, Microsoft.Extensions.AI); they are pure HTTP over the
PCM stream and work unchanged once `AddLinuxAudio()` has supplied an `IAudioSource`. For recognition
without a cloud account at all, see **Whisper on-device** below.

Notes:

- **No resampler ships in this library.** Streams are opened at exactly the format required (16 kHz
  mono for capture, a decoded clip's native rate for playback); PulseAudio converts server-side and
  ALSA's `default` device converts through its `plug` plugin.
- **Playback decodes in managed code.** Linux has no system media decoder to hand a stream to, so
  MP3 (what Azure, OpenAI and ElevenLabs return by default) is decoded with `NLayer`, and WAV/PCM
  directly. Other containers throw `NotSupportedException` naming the format.
- **Voice processing is best-effort.** PulseAudio exposes echo cancellation as a virtual source from
  `module-echo-cancel`; when it is loaded, `AudioProcessingOptions` with `EchoCancellation` selects
  it, otherwise capture is raw.
- **Runtime dependencies** are the distro's own: `libpulse-simple.so.0` (usually `libpulse0`) or
  `libasound.so.2` (usually `libasound2`). Check `LinuxAudioServiceCollectionExtensions.IsLinuxAudioAvailable`
  at startup to fail fast where neither is present.
- `IAudioDevices.ShowOutputPicker()` is a no-op — Linux has no system route picker equivalent to
  iOS's `AVRoutePickerView`; routing lives in the desktop environment's sound settings. `Changed`
  fires on PulseAudio/PipeWire only (ALSA has no change notification).

### Whisper on-device (macOS, Windows, Linux, iOS, Android)

**`Shiny.Speech.Whisper`** runs OpenAI's Whisper locally through
[whisper.cpp](https://github.com/ggerganov/whisper.cpp) (via
[Whisper.net](https://github.com/sandrohanea/whisper.net)). No cloud account, no API key, no network
after the model is downloaded, no per-minute billing, and no dependency on the OS recognizer — it
works on a Mac with Dictation and Siri turned off. Audio never leaves the device.

It does two jobs with one loaded model:

- **Live recognition** — a normal `ISpeechToTextService` (`ListenUntilSilence()`,
  `StatementAfterKeyword()` and the rest work unchanged).
- **File transcription** — `IWhisperTranscriber` turns a recorded WAV (any sample rate, any channel
  count) into text with timestamped segments.

```csharp
using Shiny;
using Shiny.Speech.Whisper;
using Whisper.net.Ggml;

// Linux only: call AddLinuxAudio() first — it supplies the IAudioSource live recognition reads.
// iOS, Mac Catalyst, macOS, Android and Windows get theirs from Shiny.Audio automatically.
builder.Services.AddWhisperSpeechToText(new WhisperConfig
{
    ModelType = GgmlType.BaseEn,
    AutoDownloadModel = false,               // the app downloads the model from its own UI
    InitialPrompt = "Shiny, MAUI, Blazor"    // bias the decoder toward your vocabulary
});

// File transcription only (no microphone, no IAudioSource):
builder.Services.AddWhisperTranscriber(new WhisperConfig { ModelType = GgmlType.BaseEn });
```

```csharp
var result = await transcriber.TranscribeFileAsync(path, new WhisperTranscriptionOptions
{
    Language = "auto",                       // or "en", "de", ...
    Translate = false,                       // true: translate to English
    Progress = new Progress<double>(p => Progress = p)
}, ct);

Console.WriteLine(result.Text);
foreach (var segment in result.Segments)
    Console.WriteLine($"{segment.Start:mm\\:ss} {segment.Text}");
```

**Models.** `WhisperModels.All` is a catalog an app can show as a picker: display name, file name,
direct download URL, exact size in bytes, SHA-256, English-only or multilingual, relative speed and
accuracy, and a "good for" line. `WhisperModels.GetRecommended()` picks a default for the current
device (Base on desktops, Base Q5_1 on phones, Tiny Q5_1 on a Raspberry Pi).

```csharp
var model = WhisperModels.GetRecommended(englishOnly: true);  // Base (English), 148 MB on a desktop

if (!store.IsDownloaded(model))                                // IWhisperModelStore
{
    await store.DownloadAsync(model, new Progress<WhisperDownloadProgress>(p =>
        Status = $"{p.BytesDownloaded:N0} of {p.TotalBytes:N0}"), ct);
}
await models.PrepareAsync();                                  // WhisperFactoryCache: load once, up front
```

**Bring your own downloader.** Download `model.DownloadUri` to `store.GetModelPath(model)` with any
downloader (resumable, background transfer); the provider and transcriber pick the file up from there.
`IsDownloaded` only returns true for a file with the catalog's exact size and a ggml header, so a
partial download reads as "not downloaded" instead of reaching native code.

Models are cached in `~/Library/Application Support/shiny.speech/whisper` on macOS,
`%LOCALAPPDATA%\shiny.speech\whisper` on Windows, `$XDG_DATA_HOME/shiny.speech/whisper`
(`~/.local/share/...`) on Linux and the app's private data folder on iOS / Android
(`WhisperConfig.ModelDirectory` overrides it). `store.Delete(model)` removes one.

Notes:

- **Natives.** The bundled `Whisper.net.Runtime` covers `win-x64/x86/arm64`, `linux-x64/arm64/arm`,
  `osx-x64`, `osx-arm64` (with the **Metal** GPU backend built in, used when `UseGpu` is true, the
  default), iOS, Mac Catalyst and Android. Add `Whisper.net.Runtime.Cuda` / `.Vulkan` / `.CoreML` /
  `.OpenVino` to the app for other accelerators, or `Whisper.net.Runtime.NoAvx` for x64 CPUs without
  AVX/AVX2/FMA/F16C.
- **Each app gets only its own natives.** A `buildTransitive` targets file trims Whisper.net's natives to
  the consuming project, including apps that get the package through a class library: a macOS app
  gets only `macos-<arch>` (copied into `Contents/MonoBundle/runtimes/`, not linked), iOS / Mac
  Catalyst / Android use Whisper.net's own static or per-ABI libraries, Windows gets `win-<arch>`, and
  a plain .NET app gets its RID's natives, or every RID when none is set. Opt out with
  `<ShinyWhisperFilterNatives>false</ShinyWhisperFilterNatives>`.
- **Speech-to-text only.** There is no Whisper TTS.
- **No partial results in live recognition.** Whisper is a batch model with a 30-second window. The
  provider runs voice activity detection over the mic stream and turns each speech→silence segment
  into one `IsFinal = true` result. Tune with `SilenceRmsThreshold`, `MinUtteranceDurationMs` and
  `MaxUtteranceDurationMs`.
- **Hallucination guards are on by default.** `FilterNonSpeechAnnotations` strips `[BLANK_AUDIO]` /
  `(wind blowing)` annotations in both live and file transcription.
- **`Shiny.Speech.Linux.Whisper` has been removed** in favour of this package. Replace
  `AddLinuxWhisperSpeechToText(...)` with `AddWhisperSpeechToText(...)` and `using Shiny.Speech.Linux;`
  with `using Shiny.Speech.Whisper;` — the config properties are the same (`UseGpu` now defaults to
  true), and existing Linux model caches in `~/.local/share/shiny.speech/whisper` are reused.

### Parakeet on-device (macOS, Windows, Linux, Android, iOS, Mac Catalyst)

**`Shiny.Speech.Parakeet`** runs NVIDIA's **Parakeet TDT 0.6B** locally: through
[sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx) on macOS, Windows, Linux and Android, and through Core ML on the
Neural Engine ([FluidAudio](https://github.com/FluidInference/FluidAudio)) on iOS and Mac Catalyst. Like Whisper it
needs no cloud account, no network once the model is downloaded and no OS recognizer, but it is much faster at the
same accuracy: on Apple silicon (CPU, 4 threads) 34 seconds of speech decode in under a second, and the model loads in
about one. That makes it the engine for **push to talk**: keep the audio while a key is held and transcribe it when
it's let go.

- **Models:** `ParakeetModels.TdtV3` (25 European languages, detected automatically) and
  `ParakeetModels.TdtV2English` (English only, slightly better at it) everywhere. On macOS, Windows, Linux and
  Android they are sherpa-onnx's int8 exports (about 670 MB, four files); on iOS and Mac Catalyst the same names are
  Core ML builds (about 480 MB, a folder of `*.mlmodelc` bundles). Every model is pinned to a revision with each
  file's size and SHA-256. The weights are CC-BY-4.0: credit NVIDIA.
- **iOS and Mac Catalyst also offer** `ParakeetModels.Ultra` (more accurate than v3 in every language, same speed,
  about 630 MB), `ParakeetModels.Redux` (the smallest, about 220 MB, iOS 18+) and `ParakeetModels.Phonon2English`
  (English only, the fastest, iOS 18+). `ParakeetModels.All` lists only the models this device can run;
  `model.IsSupported` and `model.MinimumIosVersion` say why one is missing.
- **Output** comes with punctuation and capitals.
- **Memory:** sherpa-onnx takes about 2 GB while loaded, so `ParakeetRecognizerCache` lets the model go after
  `ParakeetConfig.UnloadAfter` (10 minutes by default) and loads it again on the next use.
- **Platforms:** sherpa-onnx ships natives for osx-arm64/x64, win-x64/arm64/x86, linux-x64/arm64 and
  android-arm64/x64. iOS and Mac Catalyst need **17.0 or later** (FluidAudio's minimum).

#### iOS and Mac Catalyst (Core ML)

The `-ios` and `-maccatalyst` builds run the model's Core ML build on the Neural Engine. The package carries
`ShinyParakeetNative.framework` (FluidAudio's speech-to-text behind a small C API, about 3.8 MB on a device), which
the app links and embeds on its own: there is nothing to add to the app project except a 17.0 deployment target.

- **Same API, same downloader:** `IParakeetModelStore` downloads, verifies and deletes Core ML models exactly as it
  does the sherpa-onnx ones, with progress, `AutoDownloadModel = false` and `ModelPath` all working. Downloaded
  models are kept out of iCloud backup.
- **First load is slow, later loads are not:** Core ML compiles the model for the device the first time (measured on
  an Apple silicon Mac: 8 to 12 s for v3, v2 and Ultra, about a minute for Phonon-2, about **7 minutes for Redux**),
  then reloads in a fraction of a second. Offer Redux only where its small download matters more than that wait. Call
  `ParakeetRecognizerCache.PrepareAsync()` early, e.g. when the user turns dictation on.
- **Speed:** on Mac Catalyst (Apple silicon), 2.5 s of speech transcribes in about 40 ms with v3.
- `Threads` and `Provider` are sherpa-onnx settings and are ignored here.

```csharp
using Shiny;
using Shiny.Speech.Parakeet;

// Push to talk and files (no microphone of its own):
builder.Services.AddParakeetTranscriber(new ParakeetConfig
{
    Model = ParakeetModel.TdtV3,
    AutoDownloadModel = false     // the app downloads the model from its own UI
});

// Or live recognition as an ISpeechToTextService (one result per utterance, split on pauses):
builder.Services.AddParakeetSpeechToText(ParakeetModel.TdtV2English);
```

```csharp
var model = ParakeetModels.GetRecommended(englishOnly: false);
if (!store.IsDownloaded(model))                                   // IParakeetModelStore
    await store.DownloadAsync(model, new Progress<ParakeetDownloadProgress>(p => Fraction = p.Fraction), ct);
await cache.PrepareAsync();                                       // ParakeetRecognizerCache: load up front

// The key went down: capture 16 kHz PCM. It came up:
var result = await transcriber.TranscribePcm16Async(pcm, sampleRate: 16000, cancellationToken: ct);
Console.WriteLine(result.Text);                                   // "Remember to buy milk."
```

**Bring your own downloader.** Put each of `model.Files` in `store.GetModelDirectory(model)` at its path (`Name`
may contain folders on iOS, e.g. `Encoder.mlmodelc/weights/weight.bin`; download `model.GetDownloadUri(file)`); a
model counts as downloaded only when every file is there at its size. A model folder of your own goes in
`ParakeetConfig.ModelPath`, holding `model.RequiredEntries`.

**Building the native framework.** `native/build-parakeet.sh` (macOS, Xcode 26 or later) builds
`ShinyParakeetNative.xcframework.zip` into `src/speech/Shiny.Speech.Parakeet/native/` from the Swift package in
`native/ShinyParakeetNative` (FluidAudio pinned to an exact version, speech-to-text only). CI builds it in the
workflow's `native` job; a Release build of the library fails without it.

### Browser (Blazor WebAssembly)

No manifest changes and **no `<script>` tag** needed — the browser prompts the user for microphone access automatically, and the JS interop module ships **inside the `Shiny.Audio` package** as a static web asset (`_content/Shiny.Audio/shiny-audio.js`). It is loaded on demand via `JSHost.ImportAsync`, so referencing `Shiny.Speech` (or `Shiny.Audio` directly) is all that's required.

> **Note:** `IAudioSource` captures raw PCM audio in the browser using the Web Audio API (`getUserMedia` + `ScriptProcessorNode`), downsampled to 16kHz 16-bit mono. Audio playback (`IAudioPlayer`) accepts any browser-supported format via a base64 data URL.

### iOS/macOS

Add to `Info.plist`:
```xml
<key>NSSpeechRecognitionUsageDescription</key>
<string>Speech recognition description</string>
<key>NSMicrophoneUsageDescription</key>
<string>Microphone description</string>
```

### Android

Add to `AndroidManifest.xml`:
```xml
<uses-permission android:name="android.permission.RECORD_AUDIO" />
<uses-permission android:name="android.permission.MODIFY_AUDIO_SETTINGS" />
```
`MODIFY_AUDIO_SETTINGS` is required for the TTS audio-level Visualizer, the native STT beep suppression and `IAudioDuplex` (call mode and speakerphone routing).

Nothing else is needed. `Shiny.Speech` ships its own library manifest carrying the `<queries>`
declaration that makes the platform recognition service visible on API 30+, and it merges into your
app automatically:

```xml
<queries>
    <intent><action android:name="android.speech.RecognitionService" /></intent>
</queries>
```

Without it, package visibility filtering hides the recognition service, `IsSupported` is `false` and
`RequestAccess()` returns `AccessState.NotSupported` before the microphone permission is ever
requested. Permissions are deliberately *not* declared by the library — `RECORD_AUDIO` is a dangerous
permission and would surface in the store listing of an app that only uses text-to-speech.

---

# Shiny.AiConversation

Session-based AI conversations for .NET apps on top of [Microsoft.Extensions.AI](https://devblogs.microsoft.com/dotnet/introducing-microsoft-extensions-ai/):
streamed replies, typed questions, persisted and resumable sessions, and token/context tracking.

[![NuGet](https://img.shields.io/nuget/v/Shiny.AiConversation.svg)](https://www.nuget.org/packages/Shiny.AiConversation/)

> The package-level readme lives at [`src/aiconversation/readme.md`](src/aiconversation/readme.md).

> **v3 is a session-based rewrite** (breaking: `IAiConversationService`, `IMessageStore` and `IContextProvider`
> are gone). The core package no longer depends on Shiny.Speech or Shiny.Audio; voice lives in
> `Shiny.AiConversation.Voice`, the chat UI in `Shiny.AiConversation.Maui`.

## Features

- **Sessions** — `IAiSessionManager` starts, resumes (`Get` / `GetLatest`), queries and deletes sessions. Sessions never end; they're persisted and can be picked up again at any time
- **Streaming turns** — `session.Send(...)` returns an `IAiTurn` whose events stream text as it arrives; a new `Send` supersedes the active turn
- **Typed questions** — the model calls the built-in `ask_user` tool when it needs an answer; the session moves to `AwaitingUser` with `PendingQuestions` (optionally with multiple-choice `AiChoice`s). A reply that ends in `?` still keeps the conversation open
- **Interruption** — `turn.Interrupt(spokenText)` records what the user actually heard, and the model is told the reply was cut off
- **Usage & context** — cumulative `SessionUsage` for billing and a `ContextSnapshot` for how full the context window is, with `Normal` / `Warning` / `Critical` pressure for the UI to act on
- **Interceptors** — `ISessionInterceptor` adds tools and system prompts per session (`OnSessionLoaded`) or per turn (`OnBeforeTurn`), optionally by `Profile`
- **Honest persistence** — the user message is stored before the model is called and the reply is stored as streaming then finalized, so failures and crashes leave an accurate record. Tool calls are persisted too
- **One event stream** — `session.GetEvents()` is an `IAsyncEnumerable` that starts with a `Snapshot`, so a UI binds to one ordered stream
- **Compaction** — sessions never end, so older messages are folded into a rolling summary: on demand with `session.Compact()`, or automatically as a safety net near the context limit. A failed summary degrades to a hard trim, never a failed turn
- **Assistant memory** — a silent `memory` tool lets the AI keep notes across conversations (session, profile or global scope) without reading them aloud. Only an index goes into each prompt, limits are fed back to the model, and `manager.Memory` lets the user see, edit and delete everything. On by default
- **Conversation search** — opt-in `search_conversations` / `read_conversation` tools find things in past (and compacted) conversations; plus optional session titles and long-term memory from recent sessions' summaries
- **SQLite persistence** — `Shiny.AiConversation.Stores.SqliteDocDb` stores sessions, messages and memory with database-checked concurrency and full-text search
- **Voice** — `Shiny.AiConversation.Voice` drives a session by voice: push-to-talk, optional wake word, follow-up answers without the wake word, interruption (quiet words or full barge-in) and sentence-by-sentence text-to-speech that starts before the reply is finished. Works with any Shiny.Speech provider
- **MAUI chat UI** — `AiChatView` binds a `ChatView` to a session: streamed bubbles, choice chips, history paging, photos, a push-to-talk action and context warnings; `AiMemoryView` shows (and edits) what the assistant remembers
- **Images & camera** — `AiInput.WithImage(...)` sends photos (stored as attachments, never inline); `Shiny.AiConversation.Maui.Camera` lets the assistant ask to use the camera (photo, or text/barcode/document scans) after asking the user
- **AG-UI & A2UI** — `Shiny.AiConversation.AgUi` runs a session as an [AG-UI](https://docs.ag-ui.com) agent, so the Shiny `AgentView` (MAUI and Blazor) or any AG-UI front end renders it: streamed text, tool calls, `ask_user` questions as interrupts with their choices. A user message can carry images, PDFs and text files (`AgUiAttachments.Image` / `Document`): images and PDFs go to the model as attachments, a text file as its text. `opts.AddAgUiRenderTool()` lets the model draw interactive [A2UI](https://a2ui.org) surfaces from the Shiny Controls catalog (DataGrid, Gauge, DateRangePicker, ...), and `opts.AddAgUiChatClient(url)` uses a remote AG-UI agent as the chat client

## Quick Start

```csharp
// Register an IChatClient in DI (from any Microsoft.Extensions.AI-compatible provider)
builder.Services.AddChatClient(new OpenAIClient("your-api-key").GetChatClient("gpt-4o").AsIChatClient());

builder.Services.AddShinyAiConversation(opts =>
{
    opts.SetSqliteDocDbStores(Path.Combine(FileSystem.AppDataDirectory, "ai.db"));   // default: in-memory
    opts.AddInterceptor<MyInterceptor>();                       // optional: tools + prompts
    opts.AddTool(AIFunctionFactory.Create(GetWeather), AiToolFlags.None);
    opts.AddSessionTitles();                                    // optional built-ins
    opts.AddConversationSearch();
    opts.AddLongTermMemory();
    // opts.ConfigureMemory(m => m with { Enabled = false });   // memory is on by default
});

// Voice (register your Shiny.Speech providers yourself, e.g. AddSpeechServices() or a cloud provider)
builder.Services.AddShinyAiConversationVoice(voice => voice.AddVoiceSelectionTools());

// MAUI: let the assistant use the camera (needs .UseShinyCamera() on the app builder)
builder.Services.AddAiConversationCamera();
```

### Chat client providers

```csharp
// Ready-made static OpenAI-compatible provider (Shiny.AiConversation.OpenAi)
opts.AddStaticOpenAIChatClient(apiToken: "your-api-key", endpointUri: "https://api.openai.com/v1", modelName: "gpt-4o");

// MAUI GitHub Copilot — self-contained device-code OAuth, tokens in SecureStorage (Shiny.AiConversation.Maui.GithubCopilot)
opts.AddGithubCopilotChatClient();
```

For other backends, implement `IChatClientProvider` and register with `opts.SetChatClientProvider<MyProvider>()`.
Set `ContextWindow` on the provider (or `AiSessionSettings.ContextWindow`) to get context pressure.

### Talk to the AI

```csharp
public class ChatViewModel(IAiSessionManager sessions)
{
    IAiSession? session;

    public async Task Send(string text)
    {
        this.session ??= await sessions.GetLatest() ?? await sessions.Start();

        var turn = this.session.Send(AiInput.Text(text));
        await foreach (var e in turn.Events)
        {
            if (e is TextDelta delta)
                AppendToBubble(delta.Text);
        }

        var result = await turn.Completion;   // never throws; check result.Outcome
        if (result.Outcome == AiTurnOutcome.AwaitingUser)
            ShowChoices(this.session.PendingQuestions);
    }

    // a tapped choice goes back as a normal message
    public void Answer(AiQuestion question, AiChoice choice)
        => this.session!.Send(AiInput.Answer(question, choice.Id));
}
```

A UI that wants everything (both sides of the conversation, state, usage, errors) subscribes once:

```csharp
await foreach (var e in session.GetEvents(ct))   // first item is always a Snapshot
{
    switch (e)
    {
        case MessageAdded m: ...; break;
        case TurnEventOccurred { Event: TextDelta d }: ...; break;
        case StateChanged s: ...; break;
        case ContextPressureChanged p: ...; break;  // e.g. "this conversation is getting long"
    }
}
```

## API Overview

| Type | Description |
|------|-------------|
| `IAiSessionManager` | `Start(settings)`, `Get(id)`, `GetLatest()`, `Query(query)`, `Delete(id)`. Stateless: every load returns a new instance that the caller disposes |
| `IAiSession` | `Send(input)`, `GetEvents()`, `GetMessages(beforeSequence, count)`, `SetTitle`, `UpdateSettings`; `State`, `PendingQuestions`, `Usage`, `Context`, `ActiveTurn` |
| `IAiTurn` | `Events` (replayable), `Completion` (`AiTurnResult` with `Outcome`: Completed / AwaitingUser / Interrupted / Superseded / Failed), `Interrupt(spokenText)` |
| `AiInput` | `Text(...)`, `Voice(...)` (asks for spoken-style replies and at most one question), `Answer(question, choiceIds)` |
| `AiSessionSettings` | Persisted per session: `Profile`, `ContextWindow`, warning/critical thresholds, `Tags`, `Metadata`, `ExcludeFromSearch` |
| `ISessionInterceptor` | `OnSessionLoaded` (runs on Start **and** every Get), `OnBeforeTurn`, `OnAfterTurn` |
| `IAiSessionStore` | Session headers + append-only messages. `InMemoryAiSessionStore` is the default; `SetSqliteDocDbStores(path)` for SQLite |
| `IAiMemoryService` | `manager.Memory`: list, view, edit and delete what the assistant remembers ("forget everything" = `Clear()`) |
| `CompactionSettings` | Per session: `AutoCompactThreshold` (0.95, null disables), `KeepRecentMessages`, `MaxMessages`, `FlushToMemory` |
| `AiMemoryOptions` | `Enabled`, `DisabledProfiles` and the soft limits (document size, index size, scope size, writes per turn) |
| `IChatClientProvider` | Supplies the `IChatClient`; optional `ContextWindow`. The session adds function invocation itself when the client lacks it |
| `IVoiceConversation` | `Attach(session, options)`, `PushToTalk()`, `StopSpeaking()`, `Pause()` / `Resume()`, `Detach()`, `GetEvents()`; `State` (Off / WaitingForWakeWord / Listening / FollowUp / Thinking / Speaking / Paused) |
| `VoiceOptions` | `WakeWord` (off by default), `Interruption` (Off / QuietWords / Full), `QuietWords`, `FollowUpTimeout`, `Acknowledgement` (None / AudioBlip / LessWordy / Full) |
| `AiChatView` | MAUI `ChatView` bound to `Session` (or it resumes the latest session itself) |

## Dependencies

| Package | Purpose |
|---------|---------|
| [Microsoft.Extensions.AI](https://www.nuget.org/packages/Microsoft.Extensions.AI) | `IChatClient` abstraction and the tool loop |
| Shiny.Speech (this repo) | Speech-to-text / text-to-speech for `Shiny.AiConversation.Voice` |
| [Shiny.Maui.Controls](https://shinylib.net/controls/) | `ChatView` and the camera modal for the MAUI packages |

## Samples

- [MAUI sample](samples/MauiSample) — chat, voice (Aura), settings and assistant memory, sharing one session through a small `ConversationHost`
- [Blazor sample](samples/BlazorSample) — the same over browser speech (deployed to https://shinyorg.github.io/speech/)

## License

MIT

## Commercial Support

Shipping this to production? [ShinySoft Technologies](https://shinysoft.biz), the company that builds and maintains the Shiny libraries, offers priority issue response, support agreements, architecture reviews and private office hours. See [Commercial Support](https://shinylib.net/foundation/support/?utm_source=github&utm_medium=readme#commercial-support) or [get in touch](https://shinysoft.biz/contact?utm_source=github&utm_medium=readme). Community support through GitHub issues and discussions stays free.
