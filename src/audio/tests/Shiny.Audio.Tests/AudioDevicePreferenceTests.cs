namespace Shiny.Audio.Tests;

/// <summary>
/// One rule chooses a device from a preference list everywhere: the first one connected, else the system default; and a
/// list wins over the older single device, which otherwise counts as a one-item list.
/// </summary>
public class AudioDevicePreferenceTests
{
    static readonly AudioDevice BuiltIn = new("built-in", "Built-in Microphone", AudioDeviceIo.Input, AudioDeviceType.BuiltInMic, true);
    static readonly AudioDevice Usb = new("usb", "USB Microphone", AudioDeviceIo.Input, AudioDeviceType.Usb, false);
    static readonly AudioDevice Headset = new("headset", "Headset", AudioDeviceIo.Input, AudioDeviceType.Bluetooth, false);

    [Test]
    public async Task Ordered_ListWins()
        => await Assert.That(AudioDevicePreference.Ordered([Usb, Headset], BuiltIn)).IsEquivalentTo(new[] { Usb, Headset });

    [Test]
    public async Task Ordered_SingleIsAOneItemList()
    {
        await Assert.That(AudioDevicePreference.Ordered(null, Usb)).IsEquivalentTo(new[] { Usb });
        await Assert.That(AudioDevicePreference.Ordered([], Usb)).IsEquivalentTo(new[] { Usb });
    }

    [Test]
    public async Task Ordered_NothingIsEmpty()
        => await Assert.That(AudioDevicePreference.Ordered(null)).IsEmpty();

    [Test]
    public async Task FirstConnected_TakesTheFirstThere()
        => await Assert.That(AudioDevicePreference.FirstConnected([Usb, Headset], [BuiltIn, Headset, Usb])).IsEqualTo(Usb);

    [Test]
    public async Task FirstConnected_SkipsOnesGone()
        => await Assert.That(AudioDevicePreference.FirstConnected([Usb, Headset], [BuiltIn, Headset])).IsEqualTo(Headset);

    [Test]
    public async Task FirstConnected_NoneThere_IsTheDefault()
    {
        await Assert.That(AudioDevicePreference.FirstConnected([Usb, Headset], [BuiltIn])).IsNull();
        await Assert.That(AudioDevicePreference.FirstConnected([], [BuiltIn])).IsNull();
    }

    [Test]
    public async Task FirstConnected_ReturnsTheConnectedListsDevice()
    {
        // The platform's own listing (its current name) is what comes back, matched by id.
        var renamed = Usb with { Name = "USB Microphone (2)" };
        await Assert.That(AudioDevicePreference.FirstConnected([Usb], [renamed])!.Name).IsEqualTo("USB Microphone (2)");
    }

    [Test]
    public async Task FirstConnected_ByLookup_StopsAtTheFirstFound()
    {
        var asked = new List<string>();
        var found = AudioDevicePreference.FirstConnected([Usb, Headset, BuiltIn], device =>
        {
            asked.Add(device.Id);
            return device.Id == "headset" ? "native-headset" : null;
        });
        await Assert.That(found).IsEqualTo("native-headset");
        await Assert.That(asked).IsEquivalentTo(new[] { "usb", "headset" });
    }

    [Test]
    public async Task FirstConnectedAsync_StopsAtTheFirstFound()
    {
        var found = await AudioDevicePreference.FirstConnectedAsync([Usb, Headset], device => Task.FromResult(device.Id == "usb" ? "native-usb" : null));
        await Assert.That(found).IsEqualTo("native-usb");
    }

    [Test]
    public async Task CaptureOptions_PreferredInputs_FollowTheRule()
    {
        await Assert.That(new AudioCaptureOptions { InputDevice = BuiltIn, InputDevices = [Usb] }.PreferredInputs).IsEquivalentTo(new[] { Usb });
        await Assert.That(new AudioCaptureOptions { InputDevice = BuiltIn }.PreferredInputs).IsEquivalentTo(new[] { BuiltIn });
        await Assert.That(AudioCaptureOptions.None.PreferredInputs).IsEmpty();
    }

    [Test]
    public async Task PlaybackOptions_PreferredOutputs()
    {
        var speaker = new AudioDevice("speaker", "Speaker", AudioDeviceIo.Output, AudioDeviceType.BuiltInSpeaker, true);
        await Assert.That(new AudioPlaybackOptions { OutputDevices = [speaker] }.PreferredOutputs).IsEquivalentTo(new[] { speaker });
        await Assert.That(AudioPlaybackOptions.None.PreferredOutputs).IsEmpty();
    }
}
