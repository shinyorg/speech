using System.Text.RegularExpressions;
using AVFoundation;
using Foundation;
using Microsoft.Extensions.Logging;
using Speech;
using Shiny.Audio;

namespace Shiny.Speech;

public class SpeechToTextImpl(ILogger<SpeechToTextImpl> logger) : ISpeechToTextService
{
    readonly object stateLock = new();

    SFSpeechRecognizer? speechRecognizer;
    AVAudioEngine? audioEngine;
    SFSpeechAudioBufferRecognitionRequest? request;
    SFSpeechRecognitionTask? recognitionTask;
    CancellationTokenSource? silenceTimer;
    Regex? keywordPattern;
    TimeSpan silenceTimeout;
    bool preferOnDevice;
    bool deactivateSessionOnStop = true;
    AudioProcessingOptions processing = AudioProcessingOptions.VoiceChat;
    IReadOnlyList<AudioDevice> inputDevices = [];

    // A route change (CarPlay connecting, a headset, Bluetooth HFP) stops AVAudioEngine and can change the
    // input format; an interruption (a call, Siri, a navigation prompt in CarPlay) deactivates the session.
    // Neither restarts on its own, so without these the mic silently goes dead while IsListening stays true.
    NSObject? configObserver;
    NSObject? interruptionObserver;
    bool rebuilding;

    // Consecutive recoverable errors since the last result. A hard error ends the underlying
    // SFSpeechRecognitionTask, so without re-arming the mic stays open and nothing is ever
    // recognized again — the session looks alive and is not. See SpeechRetryPolicy.
    int consecutiveErrors;

    // Dedup state — suppress KeywordHeard re-fires from trailing-audio carry-over.
    // SFSpeechRecognizer can deliver a final result with the previous best-guess text
    // when a re-armed task receives only silence or the tail of the prior utterance.
    string? lastKeywordFinalText;
    DateTime lastKeywordFinalTime;
    static readonly TimeSpan KeywordDedupWindow = TimeSpan.FromSeconds(3);

    public bool IsSupported =>
        SFSpeechRecognizer.AuthorizationStatus != SFSpeechRecognizerAuthorizationStatus.Restricted;

    public bool IsListening { get; private set; }
    public bool IsInputAnalysisSupported => true;

    public event EventHandler<SpeechRecognitionResult>? ResultReceived;
    public event EventHandler<string>? KeywordHeard;
    public event EventHandler<SpeechRecognitionError>? Error;
    public event EventHandler<double>? InputLevelChanged;

    public Task<AccessState> RequestAccess()
    {
        var tcs = new TaskCompletionSource<AccessState>(TaskCreationOptions.RunContinuationsAsynchronously);

        SFSpeechRecognizer.RequestAuthorization(status =>
        {
            switch (status)
            {
                case SFSpeechRecognizerAuthorizationStatus.Authorized:
#if MACOS
                    tcs.TrySetResult(AccessState.Available);
#else
                    var audioSession = AVAudioSession.SharedInstance();
                    audioSession.RequestRecordPermission(granted =>
                    {
                        tcs.TrySetResult(granted ? AccessState.Available : AccessState.Denied);
                    });
#endif
                    break;

                case SFSpeechRecognizerAuthorizationStatus.Denied:
                    tcs.TrySetResult(AccessState.Denied);
                    break;

                case SFSpeechRecognizerAuthorizationStatus.Restricted:
                    tcs.TrySetResult(AccessState.Restricted);
                    break;

                default:
                    tcs.TrySetResult(AccessState.Unknown);
                    break;
            }
        });

        return tcs.Task;
    }

    public Task Start(SpeechRecognitionOptions? options = null)
    {
        lock (this.stateLock)
        {
            if (this.IsListening)
                throw new InvalidOperationException("Speech recognition is already active. Call Stop() before starting again.");

            options ??= new SpeechRecognitionOptions();
            this.keywordPattern = BuildKeywordPattern(options.Keywords);
            this.silenceTimeout = options.SilenceTimeout;
            this.preferOnDevice = options.PreferOnDevice;
            this.lastKeywordFinalText = null;
            this.lastKeywordFinalTime = default;
            this.consecutiveErrors = 0;

            // Recognition has always run through Apple's voice-processing chain here, which is the
            // right default for a mic that is open while the app is speaking. Callers who need the
            // raw signal (or no Bluetooth route) now say so with AudioProcessingOptions, exactly as
            // they would for AppleAudioSource.
            var processing = options.AudioProcessing ?? AudioProcessingOptions.VoiceChat;

            var locale = options.Culture != null
                ? new NSLocale(options.Culture.Name)
                : NSLocale.CurrentLocale;

            this.speechRecognizer = new SFSpeechRecognizer(locale);
            if (!this.speechRecognizer.Available)
                throw new InvalidOperationException("Speech recognizer is not available for the requested locale.");

            this.processing = processing;
            this.deactivateSessionOnStop = options.DeactivateAudioSessionOnStop;
            this.inputDevices = AudioDevicePreference.Ordered(options.InputDevices);

#if !MACOS
            this.ConfigureAudioSession();
#endif
            this.audioEngine = new AVAudioEngine();

            // Apple's voice-processing I/O unit bundles AEC + noise suppression + AGC and cannot
            // toggle them independently, so any requested effect enables the whole chain. Must be
            // set before the engine is prepared, otherwise the input format is already locked.
            if (processing.AnyEnabled)
            {
                if (!this.audioEngine.InputNode.SetVoiceProcessingEnabled(true, out var voiceProcessingError))
                    logger.LogWarning("Failed to enable voice processing (AEC/NS/AGC): {Error}", voiceProcessingError?.LocalizedDescription);
            }

#if MACOS
            // The input node listens to the system default unless its I/O unit is pointed elsewhere, which has to
            // happen before the format is read and the engine is prepared, and after voice processing, since enabling
            // that swaps the unit underneath the node.
            if (this.inputDevices.Count > 0)
                this.SelectInputDevice(this.audioEngine.InputNode, this.inputDevices);
#endif

            try
            {
                this.StartEngineLocked(this.audioEngine);
            }
            catch
            {
                this.audioEngine.InputNode.RemoveTapOnBus(0);
                this.audioEngine = null;
                this.speechRecognizer = null;
                throw;
            }

            this.configObserver = NSNotificationCenter.DefaultCenter.AddObserver(
                AVAudioEngine.ConfigurationChangeNotification,
                _ => this.OnEngineConfigurationChange(),
                this.audioEngine
            );
#if !MACOS
            this.interruptionObserver = AVAudioSession.Notifications.ObserveInterruption((_, args) =>
                this.OnInterruption(args.InterruptionType)
            );
#endif

            this.IsListening = true;
            this.StartRecognitionTaskLocked();
        }

        logger.LogDebug("Speech recognition started");
        return Task.CompletedTask;
    }

    public Task Stop()
    {
        lock (this.stateLock)
        {
            if (!this.IsListening)
                return Task.CompletedTask;

            this.IsListening = false;
            this.silenceTimer?.Cancel();
            this.silenceTimer?.Dispose();
            this.silenceTimer = null;
            this.keywordPattern = null;
            this.RemoveObservers();

            if (this.audioEngine != null)
            {
                if (this.audioEngine.Running)
                    this.audioEngine.Stop();

                // An interruption or route change may already have stopped the engine, but the tap is still installed.
                this.audioEngine.InputNode.RemoveTapOnBus(0);
            }

            this.recognitionTask?.Cancel();
            this.recognitionTask = null;
            this.request = null;
            this.audioEngine = null;
            this.speechRecognizer = null;
            this.inputDevices = [];

#if !MACOS
            // Deactivating hands the audio route back (other apps' audio resumes), but on CarPlay it also
            // makes the car switch sources between every utterance, and it cuts off any speech the app is
            // still playing. Voice loops that stop and restart recognition per turn opt out.
            if (this.deactivateSessionOnStop)
            {
                var session = AVAudioSession.SharedInstance();
                session.SetActive(false, AVAudioSessionSetActiveOptions.NotifyOthersOnDeactivation, out _);
            }
#endif
        }

        logger.LogDebug("Speech recognition stopped");
        return Task.CompletedTask;
    }

#if !MACOS
    void ConfigureAudioSession()
    {
        var audioSession = AVAudioSession.SharedInstance();

        // A Bluetooth mic runs over HFP, which caps capture at 8 kHz narrowband — fine for
        // dictation, not for anything measuring the signal. Same opt-out as AppleAudioSource.
        // CarPlay needs nothing extra: with PlayAndRecord active, the car's microphone and speakers
        // are the route.
        var categoryOptions = AVAudioSessionCategoryOptions.DefaultToSpeaker;
        if (this.processing.AllowBluetooth)
        {
            categoryOptions |= AVAudioSessionCategoryOptions.AllowBluetooth
                | AVAudioSessionCategoryOptions.AllowBluetoothA2DP;
        }

        audioSession.SetCategory(
            AVAudioSessionCategory.PlayAndRecord,
            categoryOptions,
            out var categoryError
        );
        if (categoryError != null)
            throw new InvalidOperationException($"Failed to set audio session category: {categoryError.LocalizedDescription}");

        // VoiceChat engages Apple's AEC/NS/AGC chain at the session level; Measurement is the
        // mode that asks iOS to apply as little input processing as it can.
        var mode = this.processing.AnyEnabled
            ? AVAudioSessionMode.VoiceChat
            : AVAudioSessionMode.Measurement;

        audioSession.SetMode(mode.GetConstant()!, out var modeError);
        if (modeError != null)
            logger.LogWarning("Failed to set audio session mode to {Mode}: {Error}", mode, modeError.LocalizedDescription);

        audioSession.SetActive(true, AVAudioSessionSetActiveOptions.NotifyOthersOnDeactivation, out var activeError);
        if (activeError != null)
            throw new InvalidOperationException($"Failed to activate audio session: {activeError.LocalizedDescription}");

        // iOS routes by preference rather than by device: the session takes the first chosen port it still has as its
        // preferred input, and the route follows. Same as AppleAudioSource.
        if (this.inputDevices.Count > 0)
        {
            var port = AppleAudioRoutes.FirstAvailableInput(audioSession, this.inputDevices);
            if (port != null)
                audioSession.SetPreferredInput(port, out _);
            else
                logger.LogDebug("None of the chosen inputs is available; using the current route");
        }
    }

    void OnInterruption(AVAudioSessionInterruptionType type)
    {
        if (type == AVAudioSessionInterruptionType.Began)
        {
            // The system has already stopped the engine; the end of the interruption restarts it.
            logger.LogDebug("Speech recognition audio interrupted");
            return;
        }

        lock (this.stateLock)
        {
            if (!this.IsListening || this.audioEngine is not { } engine)
                return;

            try
            {
                // Reactivate even when the system doesn't set ShouldResume: the caller asked to listen and
                // hasn't stopped, so staying deaf until they notice is the worse outcome.
                this.ConfigureAudioSession();
                this.RestartEngineLocked(engine);
                logger.LogDebug("Speech recognition resumed after an interruption");
            }
            catch (Exception ex)
            {
                this.FailLocked("Speech recognition could not resume after an audio interruption", ex);
            }
        }
    }
#endif

#if MACOS
    /// <summary>Points the input node at the first chosen microphone connected, or leaves it on the system default when none is.</summary>
    void SelectInputDevice(AVAudioInputNode inputNode, IReadOnlyList<AudioDevice> preferred)
    {
        if (!MacAudioHardware.SelectFirstConnected(inputNode.AudioUnit, preferred, out var device, out var status))
        {
            logger.LogDebug("None of the chosen inputs is connected; using the system default");
            return;
        }
        if (status != AudioUnit.AudioUnitStatus.OK)
            logger.LogWarning("Failed to select input {Device} ({Status}); using the system default", device!.Name, status);
    }
#endif

    void OnEngineConfigurationChange()
    {
        lock (this.stateLock)
        {
            if (!this.IsListening || this.rebuilding || this.audioEngine is not { } engine)
                return;

            try
            {
                this.RestartEngineLocked(engine);
                logger.LogDebug("Speech recognition restarted after an audio configuration change");
            }
            catch (Exception ex)
            {
                this.FailLocked("Speech recognition could not restart after an audio route change", ex);
            }
        }
    }

    void RestartEngineLocked(AVAudioEngine engine)
    {
        // Caller must hold stateLock.
        this.rebuilding = true;
        try
        {
            if (engine.Running)
                engine.Stop();
            engine.InputNode.RemoveTapOnBus(0);

            this.StartEngineLocked(engine);

            // The previous request may have been fed by the old route, or ended mid-utterance when the
            // engine stopped; a fresh one keeps results from blending the two.
            this.recognitionTask?.Cancel();
            this.StartRecognitionTaskLocked();
        }
        finally
        {
            this.rebuilding = false;
        }
    }

    void StartEngineLocked(AVAudioEngine engine)
    {
        // Caller must hold stateLock.
        var inputNode = engine.InputNode;

        // Read the mic format only after the session is active and voice processing is applied, since
        // both alter it. Installing a tap with a 0 Hz / 0-channel format is a native assertion, not an
        // exception, so check it here: it happens when no input is available yet (mid route change) or
        // the session couldn't be activated (for example, recording from the background without the
        // audio background mode).
        var recordingFormat = inputNode.GetBusOutputFormat(0);
        if (recordingFormat.SampleRate <= 0 || recordingFormat.ChannelCount == 0)
            throw new InvalidOperationException(
                $"Microphone input format is invalid (sampleRate={recordingFormat.SampleRate}, channels={recordingFormat.ChannelCount}). " +
                "The audio session may not be active, or no audio input is available."
            );

        // Install the tap once for the lifetime of the engine. The engine + tap stay alive across
        // recognition-task re-arms; each new buffer is routed to whatever the current `request` is
        // at the moment the tap fires, so the mic stays open even after SFSpeechRecognitionTask
        // completes a single utterance.
        var levelThrottle = new AudioLevelThrottle();

        inputNode.InstallTapOnBus(0, 1024, recordingFormat, (buffer, when) =>
        {
            // The tap already has the mic buffers the recognizer consumes, so metering here
            // costs nothing extra and works whether recognition is on-device or server-side.
            if (levelThrottle.TryEmit(AppleAudioLevel.FromBuffer(buffer), out var level))
                this.InputLevelChanged?.Invoke(this, level);

            try { this.request?.Append(buffer); }
            catch (Exception ex) { logger.LogDebug(ex, "Ignored buffer-append during request swap"); }
        });

        engine.Prepare();
        engine.StartAndReturnError(out var engineError);
        if (engineError != null)
            throw new InvalidOperationException($"Failed to start audio engine: {engineError.LocalizedDescription}");

#if !MACOS
        var input = AVAudioSession.SharedInstance().CurrentRoute?.Inputs?.FirstOrDefault();
        logger.LogDebug(
            "Speech recognition audio started ({Rate}Hz/{Channels}ch, input={Input})",
            recordingFormat.SampleRate,
            recordingFormat.ChannelCount,
            input?.PortType ?? "unknown"
        );
#endif
    }

    void FailLocked(string message, Exception ex)
    {
        // Caller must hold stateLock. Report and stop rather than leave IsListening true over a dead mic.
        logger.LogError(ex, "{Message}", message);
        this.Error?.Invoke(this, new SpeechRecognitionError(message, ex));
        _ = this.Stop();
    }

    void RemoveObservers()
    {
        if (this.configObserver != null)
        {
            NSNotificationCenter.DefaultCenter.RemoveObserver(this.configObserver);
            this.configObserver = null;
        }
        this.interruptionObserver?.Dispose();
        this.interruptionObserver = null;
    }

    void StartRecognitionTaskLocked()
    {
        // Caller must hold stateLock.
        if (this.speechRecognizer == null)
            return;

        var newRequest = new SFSpeechAudioBufferRecognitionRequest
        {
            ShouldReportPartialResults = true,
            TaskHint = SFSpeechRecognitionTaskHint.Dictation
        };
        if (this.preferOnDevice && this.speechRecognizer.SupportsOnDeviceRecognition)
            newRequest.RequiresOnDeviceRecognition = true;

        this.request = newRequest;
        this.recognitionTask = this.speechRecognizer.GetRecognitionTask(newRequest, this.HandleRecognition);
        this.ResetSilenceTimer(this.silenceTimeout);
    }

    void HandleRecognition(SFSpeechRecognitionResult? result, NSError? error)
    {
        var shouldReArm = false;

        if (error != null)
        {
            // 203 = "No speech detected"; 216 = "Retry"; 1110 = recoverable session end.
            // These are normal end-of-task conditions on iOS — re-arm to keep the mic open.
            if (error.Code == 203 || error.Code == 216 || error.Code == 1110)
            {
                logger.LogDebug("Speech recognition task ended: {Error}", error.LocalizedDescription);
                shouldReArm = true;
            }
            else
            {
                logger.LogError("Speech recognition error: {Error}", error.LocalizedDescription);
                Error?.Invoke(this, new SpeechRecognitionError(
                    error.LocalizedDescription,
                    new InvalidOperationException(error.LocalizedDescription)
                ));

                // The task is finished either way. Reporting and returning would leave the mic open
                // with nothing consuming it — IsListening stays true and the caller has no way to
                // tell the session is dead — so re-arm behind a backoff instead, and only give up
                // when the failures keep coming.
                this.consecutiveErrors++;

                if (SpeechRetryPolicy.ShouldGiveUp(this.consecutiveErrors))
                {
                    logger.LogError(
                        "Speech recognition stopped after {Count} consecutive errors, the last being {Error}",
                        this.consecutiveErrors,
                        error.LocalizedDescription
                    );
                    _ = this.Stop();
                    return;
                }

                this.ReArmAfter(SpeechRetryPolicy.GetBackoff(this.consecutiveErrors));
                return;
            }
        }
        else if (result != null)
        {
            // A result means the loop is healthy again - forgive whatever failed before it.
            this.consecutiveErrors = 0;

            var text = result.BestTranscription.FormattedString;
            var isFinal = result.Final;

            float? confidence = null;
            var segments = result.BestTranscription.Segments;
            if (segments.Length > 0)
                confidence = (float)segments[^1].Confidence;

            var speechResult = new SpeechRecognitionResult(text, isFinal, confidence);
            ResultReceived?.Invoke(this, speechResult);

            if (isFinal && this.keywordPattern != null)
            {
                var match = this.keywordPattern.Match(text);
                if (match.Success && !IsDuplicateKeywordFinal(text))
                {
                    this.lastKeywordFinalText = text.Trim();
                    this.lastKeywordFinalTime = DateTime.UtcNow;
                    KeywordHeard?.Invoke(this, match.Value);
                }
            }

            if (isFinal)
                shouldReArm = true;
            else
                this.ResetSilenceTimer(this.silenceTimeout);
        }
        else
        {
            return;
        }

        if (!shouldReArm)
            return;

        lock (this.stateLock)
        {
            if (!this.IsListening)
                return;

            this.StartRecognitionTaskLocked();
        }
        logger.LogDebug("Recognition task re-armed (keep-mic-open)");
    }

    /// <summary>
    /// Re-arms recognition once <paramref name="delay"/> has passed, provided the session has not
    /// been stopped in the meantime. The audio engine and its tap stay up throughout, so the mic
    /// never closes — only the SFSpeechRecognitionTask in front of it is replaced.
    /// </summary>
    void ReArmAfter(TimeSpan delay)
    {
        logger.LogWarning("Re-arming speech recognition in {Backoff} (attempt {Count})", delay, this.consecutiveErrors);

        _ = Task.Delay(delay).ContinueWith(_ =>
        {
            lock (this.stateLock)
            {
                if (!this.IsListening)
                    return;

                this.StartRecognitionTaskLocked();
            }
            logger.LogDebug("Recognition task re-armed after error");
        });
    }

    void ResetSilenceTimer(TimeSpan timeout)
    {
        var old = this.silenceTimer;
        this.silenceTimer = new CancellationTokenSource();
        try { old?.Cancel(); } catch (ObjectDisposedException) { }
        old?.Dispose();
        var token = this.silenceTimer.Token;
        _ = Task.Delay(timeout, token).ContinueWith(_ =>
        {
            logger.LogDebug("Silence timeout reached, ending audio");
            this.request?.EndAudio();
        }, TaskContinuationOptions.OnlyOnRanToCompletion);
    }

    bool IsDuplicateKeywordFinal(string text)
    {
        if (this.lastKeywordFinalText == null)
            return false;
        if (!string.Equals(text.Trim(), this.lastKeywordFinalText, StringComparison.OrdinalIgnoreCase))
            return false;
        return DateTime.UtcNow - this.lastKeywordFinalTime < KeywordDedupWindow;
    }

    static Regex? BuildKeywordPattern(string[]? keywords)
    {
        if (keywords == null || keywords.Length == 0)
            return null;

        return new Regex(
            @"\b(" + string.Join("|", keywords.Select(Regex.Escape)) + @")\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled
        );
    }
}
