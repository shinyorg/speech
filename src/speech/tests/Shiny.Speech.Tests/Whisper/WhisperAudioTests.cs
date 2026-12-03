using Shiny.Speech.Whisper;

namespace Shiny.Speech.Tests.Whisper;

public class WhisperAudioTests
{
    [Test]
    [Arguments(16000, 1, 16, false, false)]
    [Arguments(44100, 2, 16, false, false)]
    [Arguments(48000, 2, 24, false, false)]
    [Arguments(22050, 1, 8, false, false)]
    [Arguments(8000, 1, 32, false, false)]
    [Arguments(48000, 1, 32, true, false)]
    [Arguments(44100, 2, 64, true, false)]
    [Arguments(48000, 2, 16, false, true)]
    [Arguments(32000, 6, 32, true, true)]
    public async Task ReadWav_ConvertsAnyFormatTo16kMono(int rate, int channels, int bits, bool asFloat, bool extensible)
    {
        var wav = WavBuilder.Sine(rate, channels, bits, 1.0, 440, asFloat, extensible);
        var samples = WhisperAudio.ReadWav(wav);

        await Assert.That(samples.Length).IsBetween(15990, 16000);

        // The tone survives: amplitude ~0.5 and ~440 Hz (≈880 zero crossings per second).
        var peak = samples.Skip(100).SkipLast(100).Max(Math.Abs);
        await Assert.That(peak).IsBetween(0.45f, 0.55f);

        var crossings = Enumerable
            .Range(1, samples.Length - 1)
            .Count(i => samples[i] < 0 != samples[i - 1] < 0);
        await Assert.That(crossings).IsBetween(860, 900);
    }

    [Test]
    public async Task ReadWav_16kMonoIsPassedThrough()
    {
        var wav = WavBuilder.Sine(16000, 1, 16, 0.25);
        var samples = WhisperAudio.ReadWav(wav);
        await Assert.That(samples.Length).IsEqualTo(4000);
        await Assert.That(samples[1]).IsEqualTo((short)Math.Round(0.5 * Math.Sin(2 * Math.PI * 440 / 16000) * 32767) / 32768f);
    }

    [Test]
    public async Task ReadWav_StereoIsAveraged()
    {
        // Left full positive, right silent → mono half.
        var data = new byte[] { 0xFF, 0x7F, 0x00, 0x00 };
        var samples = WhisperAudio.ReadWav(WavBuilder.Wrap(data, 16000, 2, 16));
        await Assert.That(samples.Length).IsEqualTo(1);
        await Assert.That(samples[0]).IsBetween(0.49f, 0.51f);
    }

    [Test]
    public async Task ReadWav_PlaceholderDataSizeReadsToTheEnd()
    {
        var wav = WavBuilder.Sine(16000, 1, 16, 0.5, zeroDataSize: true);
        await Assert.That(WhisperAudio.ReadWav(wav).Length).IsEqualTo(8000);
    }

    [Test]
    public async Task ReadWavAsync_ReadsFromAStream()
    {
        await using var stream = new MemoryStream(WavBuilder.Sine(48000, 2, 16, 0.5));
        var samples = await WhisperAudio.ReadWavAsync(stream);
        await Assert.That(samples.Length).IsBetween(7990, 8000);
    }

    [Test]
    public async Task ReadWav_RejectsNonWav()
        => await Assert.That(() => WhisperAudio.ReadWav("ID3 this is an mp3"u8.ToArray())).Throws<NotSupportedException>();

    [Test]
    public async Task ReadWav_RejectsCompressedWav()
    {
        var wav = WavBuilder.Wrap(new byte[100], 16000, 1, 4);   // 4-bit "PCM" stands in for ADPCM
        await Assert.That(() => WhisperAudio.ReadWav(wav)).Throws<NotSupportedException>();
    }

    [Test]
    public async Task FromPcm16_DownmixesAndResamples()
    {
        var wav = WavBuilder.Sine(32000, 2, 16, 1.0);
        var pcm = wav.AsSpan(wav.Length - (32000 * 2 * 2)).ToArray();
        var samples = WhisperAudio.FromPcm16(pcm, 32000, 2);
        await Assert.That(samples.Length).IsEqualTo(16000);
    }
}
