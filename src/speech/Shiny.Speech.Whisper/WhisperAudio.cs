using System.Buffers.Binary;

namespace Shiny.Speech.Whisper;

/// <summary>
/// Converts audio into what whisper.cpp consumes: 16 kHz mono float samples in [-1, 1].
/// </summary>
/// <remarks>
/// Whisper.net's own wave parser only accepts 16 kHz input; this reads RIFF/WAVE at any sample rate
/// and channel count — 8/16/24/32-bit integer PCM and 32/64-bit IEEE float, including
/// <c>WAVE_FORMAT_EXTENSIBLE</c> — downmixes to mono and resamples with a windowed-sinc filter.
/// Compressed formats (MP3, AAC, ADPCM) are not decoded: convert them to WAV first.
/// </remarks>
public static class WhisperAudio
{
    /// <summary>The sample rate Whisper models are trained on.</summary>
    public const int SampleRate = 16000;

    const int FormatPcm = 1;
    const int FormatIeeeFloat = 3;
    const int FormatExtensible = 0xFFFE;

    /// <summary>Reads a WAV file and returns 16 kHz mono samples.</summary>
    public static async Task<float[]> ReadWavFileAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return await ReadWavAsync(stream, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads a WAV stream (positioned at the RIFF header) and returns 16 kHz mono samples.</summary>
    /// <exception cref="NotSupportedException">The stream is not uncompressed PCM or float WAV.</exception>
    public static async Task<float[]> ReadWavAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        // Buffer the file: WAV headers are walked chunk by chunk and voice notes are small. A long
        // recording costs its PCM size once here, then 64 KB per minute as 16 kHz floats.
        byte[] bytes;
        if (stream is MemoryStream memory && memory.TryGetBuffer(out var segment))
        {
            bytes = segment.AsSpan((int)memory.Position).ToArray();
        }
        else
        {
            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy, cancellationToken).ConfigureAwait(false);
            bytes = copy.ToArray();
        }
        return ReadWav(bytes);
    }

    /// <summary>Decodes an in-memory WAV file to 16 kHz mono samples.</summary>
    /// <exception cref="NotSupportedException">The data is not uncompressed PCM or float WAV.</exception>
    public static float[] ReadWav(ReadOnlySpan<byte> wav)
    {
        if (wav.Length < 12 || !wav[..4].SequenceEqual("RIFF"u8) || !wav[8..12].SequenceEqual("WAVE"u8))
            throw new NotSupportedException("Not a RIFF/WAVE file. Only uncompressed WAV is supported; convert other formats to WAV first.");

        var format = 0;
        var channels = 0;
        var sampleRate = 0;
        var bits = 0;
        var position = 12;

        while (position + 8 <= wav.Length)
        {
            var id = wav.Slice(position, 4);
            var size = BinaryPrimitives.ReadInt32LittleEndian(wav.Slice(position + 4, 4));
            var body = position + 8;

            if (id.SequenceEqual("fmt "u8))
            {
                if (size < 16 || body + size > wav.Length)
                    throw new NotSupportedException("WAV format chunk is truncated.");

                var fmt = wav.Slice(body, size);
                format = BinaryPrimitives.ReadUInt16LittleEndian(fmt);
                channels = BinaryPrimitives.ReadUInt16LittleEndian(fmt[2..]);
                sampleRate = BinaryPrimitives.ReadInt32LittleEndian(fmt[4..]);
                bits = BinaryPrimitives.ReadUInt16LittleEndian(fmt[14..]);

                // WAVE_FORMAT_EXTENSIBLE carries the real format in the first two bytes of its sub-format GUID.
                if (format == FormatExtensible && size >= 26)
                    format = BinaryPrimitives.ReadUInt16LittleEndian(fmt[24..]);
            }
            else if (id.SequenceEqual("data"u8))
            {
                if (format == 0)
                    throw new NotSupportedException("WAV data chunk appeared before its format chunk.");

                // Streaming writers that could not seek back leave 0 or 0xFFFFFFFF: read to the end.
                var available = wav.Length - body;
                var length = size <= 0 || size > available ? available : size;
                return Decode(wav.Slice(body, length), format, channels, sampleRate, bits);
            }

            // Chunks are word-aligned.
            position = body + size + (size & 1);
            if (size < 0)
                break;
        }

        throw new NotSupportedException("WAV file has no data chunk.");
    }

    static float[] Decode(ReadOnlySpan<byte> data, int format, int channels, int sampleRate, int bits)
    {
        var supported = (format == FormatPcm && bits is 8 or 16 or 24 or 32)
            || (format == FormatIeeeFloat && bits is 32 or 64);

        if (!supported)
            throw new NotSupportedException($"Unsupported WAV encoding (format {format}, {bits}-bit). Use PCM or IEEE float WAV.");

        if (channels < 1 || sampleRate < 1)
            throw new NotSupportedException("WAV format chunk has no channels or sample rate.");

        var mono = Downmix(data, format, channels, bits);
        return Resample(mono, sampleRate, SampleRate);
    }

    static float[] Downmix(ReadOnlySpan<byte> data, int format, int channels, int bits)
    {
        var bytesPerSample = bits / 8;
        var frameSize = bytesPerSample * channels;
        var frames = data.Length / frameSize;
        var mono = new float[frames];

        for (var frame = 0; frame < frames; frame++)
        {
            var sum = 0f;
            var offset = frame * frameSize;
            for (var channel = 0; channel < channels; channel++)
                sum += ReadSample(data.Slice(offset + (channel * bytesPerSample), bytesPerSample), format, bits);

            mono[frame] = sum / channels;
        }
        return mono;
    }

    static float ReadSample(ReadOnlySpan<byte> sample, int format, int bits)
    {
        if (format == FormatIeeeFloat)
        {
            return bits == 32
                ? BinaryPrimitives.ReadSingleLittleEndian(sample)
                : (float)BinaryPrimitives.ReadDoubleLittleEndian(sample);
        }

        return bits switch
        {
            8 => (sample[0] - 128) / 128f,                                         // 8-bit WAV is unsigned
            16 => BinaryPrimitives.ReadInt16LittleEndian(sample) / 32768f,
            24 => ((sample[0] | (sample[1] << 8) | (sample[2] << 16)) << 8 >> 8) / 8388608f,
            _ => BinaryPrimitives.ReadInt32LittleEndian(sample) / 2147483648f
        };
    }

    /// <summary>
    /// Converts 16-bit little-endian PCM (any rate and channel count) to 16 kHz mono samples.
    /// </summary>
    public static float[] FromPcm16(ReadOnlySpan<byte> pcm, int sampleRate, int channels = 1)
        => Resample(Downmix(pcm, FormatPcm, channels, 16), sampleRate, SampleRate);

    /// <summary>
    /// Resamples mono audio with a Hann-windowed sinc filter. When downsampling, the cutoff drops to
    /// the new Nyquist frequency so higher frequencies don't alias into the speech band.
    /// </summary>
    public static float[] Resample(float[] input, int fromRate, int toRate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fromRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(toRate);

        if (fromRate == toRate || input.Length == 0)
            return input;

        const int HalfTaps = 16;
        var ratio = (double)toRate / fromRate;
        var cutoff = Math.Min(1d, ratio) * 0.95;
        var outputLength = (int)Math.Floor(input.Length * ratio);
        var output = new float[outputLength];

        // Filter width in input samples: wider when downsampling so the passband stays the same.
        var radius = HalfTaps / Math.Min(1d, ratio);

        for (var i = 0; i < outputLength; i++)
        {
            var center = i / ratio;
            var first = Math.Max(0, (int)Math.Ceiling(center - radius));
            var last = Math.Min(input.Length - 1, (int)Math.Floor(center + radius));

            double sum = 0;
            double weightSum = 0;
            for (var j = first; j <= last; j++)
            {
                var distance = j - center;
                var x = distance * cutoff;
                var sinc = Math.Abs(x) < 1e-9 ? 1d : Math.Sin(Math.PI * x) / (Math.PI * x);
                var window = 0.5 + (0.5 * Math.Cos(Math.PI * distance / radius));
                var weight = sinc * window;
                sum += input[j] * weight;
                weightSum += weight;
            }

            output[i] = weightSum == 0 ? 0f : (float)(sum / weightSum);
        }
        return output;
    }
}
