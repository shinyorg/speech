using System.Buffers.Binary;

namespace Shiny.Speech.Tests.Whisper;

/// <summary>Synchronous IProgress — Progress&lt;T&gt; posts to the thread pool, which makes assertions racy.</summary>
sealed class ListProgress<T> : IProgress<T>
{
    public List<T> Reports { get; } = [];
    public void Report(T value) => this.Reports.Add(value);
}

static class WavBuilder
{
    /// <summary>A sine tone, same signal on every channel.</summary>
    public static byte[] Sine(int sampleRate, int channels, int bits, double seconds, double frequency = 440, bool asFloat = false, bool extensible = false, bool zeroDataSize = false)
    {
        var frames = (int)(sampleRate * seconds);
        var bytesPerSample = bits / 8;
        var data = new byte[frames * channels * bytesPerSample];

        for (var i = 0; i < frames; i++)
        {
            var value = 0.5 * Math.Sin(2 * Math.PI * frequency * i / sampleRate);
            for (var c = 0; c < channels; c++)
                WriteSample(data.AsSpan(((i * channels) + c) * bytesPerSample, bytesPerSample), value, bits, asFloat);
        }

        return Wrap(data, sampleRate, channels, bits, asFloat, extensible, zeroDataSize);
    }

    static void WriteSample(Span<byte> target, double value, int bits, bool asFloat)
    {
        if (asFloat)
        {
            if (bits == 32)
                BinaryPrimitives.WriteSingleLittleEndian(target, (float)value);
            else
                BinaryPrimitives.WriteDoubleLittleEndian(target, value);
            return;
        }

        switch (bits)
        {
            case 8:
                target[0] = (byte)Math.Round((value * 127) + 128);
                break;
            case 16:
                BinaryPrimitives.WriteInt16LittleEndian(target, (short)Math.Round(value * 32767));
                break;
            case 24:
                var v24 = (int)Math.Round(value * 8388607);
                target[0] = (byte)v24;
                target[1] = (byte)(v24 >> 8);
                target[2] = (byte)(v24 >> 16);
                break;
            default:
                BinaryPrimitives.WriteInt32LittleEndian(target, (int)Math.Round(value * 2147483647));
                break;
        }
    }

    public static byte[] Wrap(byte[] data, int sampleRate, int channels, int bits, bool asFloat = false, bool extensible = false, bool zeroDataSize = false)
    {
        var fmtSize = extensible ? 40 : 16;
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write("RIFF"u8);
        w.Write(4 + 8 + fmtSize + 8 + 8 + data.Length + 8 + 4);
        w.Write("WAVE"u8);

        // An unrelated chunk ahead of fmt, as real files have.
        w.Write("LIST"u8);
        w.Write(4);
        w.Write("INFO"u8);

        w.Write("fmt "u8);
        w.Write(fmtSize);
        w.Write((short)(extensible ? 0xFFFE : asFloat ? 3 : 1));
        w.Write((short)channels);
        w.Write(sampleRate);
        w.Write(sampleRate * channels * bits / 8);
        w.Write((short)(channels * bits / 8));
        w.Write((short)bits);
        if (extensible)
        {
            w.Write((short)22);
            w.Write((short)bits);
            w.Write(0);
            w.Write((short)(asFloat ? 3 : 1));
            w.Write(new byte[14]);
        }

        w.Write("data"u8);
        w.Write(zeroDataSize ? 0 : data.Length);
        w.Write(data);
        w.Flush();
        return ms.ToArray();
    }
}
