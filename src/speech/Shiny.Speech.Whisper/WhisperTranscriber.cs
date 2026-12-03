using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Shiny.Speech.Whisper;

/// <summary>Default <see cref="IWhisperTranscriber"/>.</summary>
public class WhisperTranscriber : IWhisperTranscriber
{
    readonly WhisperConfig config;
    readonly WhisperFactoryCache models;
    readonly ILogger logger;

    public WhisperTranscriber(WhisperConfig config, WhisperFactoryCache models, ILogger<WhisperTranscriber>? logger = null)
    {
        this.config = config;
        this.models = models;
        this.logger = (ILogger?)logger ?? NullLogger.Instance;
    }

    public async Task<WhisperTranscription> TranscribeFileAsync(
        string path,
        WhisperTranscriptionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var samples = await WhisperAudio.ReadWavFileAsync(path, cancellationToken).ConfigureAwait(false);
        return await this.TranscribeSamplesAsync(samples, options, cancellationToken).ConfigureAwait(false);
    }

    public async Task<WhisperTranscription> TranscribeAsync(
        Stream wavStream,
        WhisperTranscriptionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var samples = await WhisperAudio.ReadWavAsync(wavStream, cancellationToken).ConfigureAwait(false);
        return await this.TranscribeSamplesAsync(samples, options, cancellationToken).ConfigureAwait(false);
    }

    public async Task<WhisperTranscription> TranscribeSamplesAsync(
        ReadOnlyMemory<float> samples,
        WhisperTranscriptionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        options ??= new WhisperTranscriptionOptions();
        var filter = options.FilterNonSpeechAnnotations ?? this.config.FilterNonSpeechAnnotations;
        var duration = TimeSpan.FromSeconds((double)samples.Length / WhisperAudio.SampleRate);

        var factory = await this.models.GetFactoryAsync(null, cancellationToken).ConfigureAwait(false);

        var builder = WhisperProcessorFactory.CreateBuilder(
            factory,
            this.config,
            options.Language ?? this.config.Language,
            options.Translate ?? this.config.Translate,
            options.InitialPrompt ?? this.config.InitialPrompt,
            // Within one file, context between whisper.cpp's 30 s windows is what keeps sentences
            // flowing; the live provider's "decode each utterance independently" default does not apply.
            noContext: false
        );

        var progress = options.Progress;
        if (progress != null)
            builder = builder.WithProgressHandler(percent => progress.Report(Math.Clamp(percent / 100d, 0d, 1d)));

        await using var processor = builder.Build();

        var segments = new List<WhisperSegment>();
        var text = new StringBuilder();
        string? language = null;
        var stopwatch = Stopwatch.StartNew();

        await foreach (var data in processor.ProcessAsync(WhisperProcessorFactory.PadToMinimum(samples), cancellationToken).ConfigureAwait(false))
        {
            language ??= data.Language;
            var segmentText = WhisperText.Clean(data.Text, filter);
            if (segmentText.Length > 0)
            {
                var segment = new WhisperSegment(data.Start, data.End, segmentText, data.Probability);
                segments.Add(segment);
                options.SegmentReceived?.Invoke(segment);

                if (text.Length > 0)
                    text.Append(' ');
                text.Append(segmentText);
            }
        }

        stopwatch.Stop();
        progress?.Report(1d);

        this.logger.LogDebug(
            "Transcribed {Duration} of audio in {Elapsed} ({Segments} segments)",
            duration,
            stopwatch.Elapsed,
            segments.Count
        );

        return new WhisperTranscription(text.ToString(), segments, language, duration, stopwatch.Elapsed);
    }
}
