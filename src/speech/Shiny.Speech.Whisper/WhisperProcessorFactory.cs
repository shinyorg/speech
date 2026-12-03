using Whisper.net;

namespace Shiny.Speech.Whisper;

/// <summary>Builds a processor from <see cref="WhisperConfig"/> plus per-call overrides.</summary>
static class WhisperProcessorFactory
{
    // Leave a core for audio capture — it matters on a 4-core Pi and costs nothing on a big box,
    // where whisper.cpp stops scaling past a handful of threads anyway.
    public static int DefaultThreads => Math.Max(1, Math.Min(Environment.ProcessorCount - 1, 4));

    public static WhisperProcessorBuilder CreateBuilder(
        WhisperFactory factory,
        WhisperConfig config,
        string language,
        bool translate,
        string? prompt,
        bool noContext)
    {
        var builder = factory
            .CreateBuilder()
            .WithLanguage(String.IsNullOrWhiteSpace(language) ? "auto" : language)
            .WithThreads(config.Threads ?? DefaultThreads)
            .WithNoSpeechThreshold(config.NoSpeechThreshold)
            .WithProbabilities();

        if (noContext)
            builder = builder.WithNoContext();

        if (translate)
            builder = builder.WithTranslate();

        if (!String.IsNullOrWhiteSpace(prompt))
            builder = builder.WithPrompt(prompt);

        return builder;
    }

    /// <summary>
    /// whisper.cpp needs at least a second of audio to build a mel spectrogram; shorter buffers are
    /// zero-padded (silence) up to it rather than rejected by the native layer.
    /// </summary>
    public static ReadOnlyMemory<float> PadToMinimum(ReadOnlyMemory<float> samples)
    {
        if (samples.Length >= WhisperAudio.SampleRate)
            return samples;

        var padded = new float[WhisperAudio.SampleRate];
        samples.Span.CopyTo(padded);
        return padded;
    }
}
