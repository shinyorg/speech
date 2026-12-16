#if MACOS
using System.Linq;
using System.Runtime.InteropServices;
using CoreFoundation;
using ObjCRuntime;

namespace Shiny.Audio;

// macOS has no AVAudioSession, so its microphones come straight from CoreAudio's HAL: every device
// object with at least one input stream is a capture device. Its UID is the stable identifier (it
// survives unplugging and reboots, unlike the AudioDeviceID, which is reassigned), so that is what
// AudioDevice.Id carries; it is resolved back to the live AudioDeviceID when capture starts. Speakers are
// the same: every device object with an output stream, resolved back when playback starts.
static class MacAudioHardware
{
    const string CoreAudio = "/System/Library/Frameworks/CoreAudio.framework/CoreAudio";

    const uint SystemObject = 1;                          // kAudioObjectSystemObject
    const uint Devices = 0x64657623;                      // 'dev#' kAudioHardwarePropertyDevices
    const uint DefaultInputDevice = 0x64496E20;           // 'dIn ' kAudioHardwarePropertyDefaultInputDevice
    const uint DefaultOutputDevice = 0x644F7574;          // 'dOut' kAudioHardwarePropertyDefaultOutputDevice
    const uint Streams = 0x73746D23;                      // 'stm#' kAudioDevicePropertyStreams
    const uint Name = 0x6C6E616D;                         // 'lnam' kAudioObjectPropertyName
    const uint DeviceUid = 0x75696420;                    // 'uid ' kAudioDevicePropertyDeviceUID
    const uint TransportType = 0x7472616E;                // 'tran' kAudioDevicePropertyTransportType
    const uint ScopeGlobal = 0x676C6F62;                  // 'glob' kAudioObjectPropertyScopeGlobal
    const uint ScopeInput = 0x696E7074;                   // 'inpt' kAudioObjectPropertyScopeInput
    const uint ScopeOutput = 0x6F757470;                  // 'outp' kAudioObjectPropertyScopeOutput
    const uint ElementMain = 0;                           // kAudioObjectPropertyElementMain
    const int NoError = 0;

    [StructLayout(LayoutKind.Sequential)]
    struct PropertyAddress
    {
        public uint Selector;
        public uint Scope;
        public uint Element;
    }

    public delegate int ListenerProc(uint objectId, uint numberAddresses, IntPtr addresses, IntPtr clientData);

    [DllImport(CoreAudio)]
    static extern int AudioObjectGetPropertyDataSize(uint objectId, ref PropertyAddress address, uint qualifierDataSize, IntPtr qualifierData, out uint dataSize);

    [DllImport(CoreAudio)]
    static extern int AudioObjectGetPropertyData(uint objectId, ref PropertyAddress address, uint qualifierDataSize, IntPtr qualifierData, ref uint dataSize, IntPtr data);

    [DllImport(CoreAudio)]
    static extern int AudioObjectAddPropertyListener(uint objectId, ref PropertyAddress address, ListenerProc listener, IntPtr clientData);

    [DllImport(CoreAudio)]
    static extern int AudioObjectRemovePropertyListener(uint objectId, ref PropertyAddress address, ListenerProc listener, IntPtr clientData);

    /// <summary>Every device with an input stream, the system default flagged as current.</summary>
    public static IReadOnlyList<AudioDevice> GetInputs() => GetDevices(AudioDeviceIo.Input);

    /// <summary>Every device with an output stream, the system default flagged as current.</summary>
    public static IReadOnlyList<AudioDevice> GetOutputs() => GetDevices(AudioDeviceIo.Output);

    static IReadOnlyList<AudioDevice> GetDevices(AudioDeviceIo io)
    {
        var defaultId = io == AudioDeviceIo.Input ? GetDefaultInputId() : GetDefaultOutputId();
        var results = new List<AudioDevice>();

        foreach (var id in GetDeviceIds())
        {
            if (!HasStreams(id, io))
                continue;

            var uid = GetString(id, DeviceUid);
            if (uid == null)
                continue;

            var type = MapTransport(GetUInt(id, TransportType, ScopeGlobal));
            // CoreAudio's 'bltn' covers the built-in speakers as well as the microphone.
            if (io == AudioDeviceIo.Output && type == AudioDeviceType.BuiltInMic)
                type = AudioDeviceType.BuiltInSpeaker;

            results.Add(new AudioDevice(uid, GetString(id, Name) ?? uid, io, type, id == defaultId));
        }
        return results;
    }

    /// <summary>The live AudioDeviceID behind a microphone's UID, or 0 when that device is no longer connected.</summary>
    public static uint FindDevice(string uid) => FindDevice(uid, AudioDeviceIo.Input);

    /// <summary>The live AudioDeviceID behind a UID with streams the given way, or 0 when it is no longer connected.</summary>
    public static uint FindDevice(string uid, AudioDeviceIo io)
    {
        foreach (var id in GetDeviceIds())
        {
            if (HasStreams(id, io) && GetString(id, DeviceUid) == uid)
                return id;
        }
        return 0;
    }

    /// <summary>
    /// Points an I/O unit (an <c>AVAudioEngine</c>'s input or output node's) at the first preferred device that's
    /// connected, by <see cref="AudioDevicePreference"/>'s rule. False, leaving the unit on the system default, when
    /// none of them is; else true, with the device chosen and the unit's status (not OK when it refused it).
    /// </summary>
    public static bool SelectFirstConnected(AudioUnit.AudioUnit? unit, IReadOnlyList<AudioDevice> preferred, AudioDeviceIo io, out AudioDevice? device, out AudioUnit.AudioUnitStatus status)
    {
        device = AudioDevicePreference.FirstConnected(preferred, d => FindDevice(d.Id, io) != 0);
        status = AudioUnit.AudioUnitStatus.OK;
        if (device == null)
            return false;

        var deviceId = FindDevice(device.Id, io);
        status = unit?.SetCurrentDevice(deviceId, AudioUnit.AudioUnitScopeType.Global) ?? AudioUnit.AudioUnitStatus.Uninitialized;
        return true;
    }

    /// <inheritdoc cref="SelectFirstConnected(AudioUnit.AudioUnit?, IReadOnlyList{AudioDevice}, AudioDeviceIo, out AudioDevice?, out AudioUnit.AudioUnitStatus)"/>
    public static bool SelectFirstConnected(AudioUnit.AudioUnit? unit, IReadOnlyList<AudioDevice> preferred, out AudioDevice? device, out AudioUnit.AudioUnitStatus status)
        => SelectFirstConnected(unit, preferred, AudioDeviceIo.Input, out device, out status);

    /// <summary>The UID of the first preferred speaker that's connected, or null for the system default.</summary>
    public static string? FirstConnectedOutputUid(IReadOnlyList<AudioDevice> preferred)
        => AudioDevicePreference.FirstConnected(preferred, d => FindDevice(d.Id, AudioDeviceIo.Output) != 0)?.Id;

    /// <summary>
    /// Calls <paramref name="listener"/> when devices come and go or the default input changes, on a
    /// CoreAudio thread. The caller keeps the delegate alive and passes the same one to
    /// <see cref="StopListening"/>.
    /// </summary>
    public static void Listen(ListenerProc listener)
    {
        var devices = Address(Devices, ScopeGlobal);
        var defaultInput = Address(DefaultInputDevice, ScopeGlobal);
        var defaultOutput = Address(DefaultOutputDevice, ScopeGlobal);
        AudioObjectAddPropertyListener(SystemObject, ref devices, listener, IntPtr.Zero);
        AudioObjectAddPropertyListener(SystemObject, ref defaultInput, listener, IntPtr.Zero);
        AudioObjectAddPropertyListener(SystemObject, ref defaultOutput, listener, IntPtr.Zero);
    }

    public static void StopListening(ListenerProc listener)
    {
        var devices = Address(Devices, ScopeGlobal);
        var defaultInput = Address(DefaultInputDevice, ScopeGlobal);
        var defaultOutput = Address(DefaultOutputDevice, ScopeGlobal);
        AudioObjectRemovePropertyListener(SystemObject, ref devices, listener, IntPtr.Zero);
        AudioObjectRemovePropertyListener(SystemObject, ref defaultInput, listener, IntPtr.Zero);
        AudioObjectRemovePropertyListener(SystemObject, ref defaultOutput, listener, IntPtr.Zero);
    }

    /// <summary>The live AudioDeviceID of the system default input, or 0 when there is none.</summary>
    public static uint GetDefaultInputId() => GetUInt(SystemObject, DefaultInputDevice, ScopeGlobal);

    /// <summary>The live AudioDeviceID of the system default output, or 0 when there is none.</summary>
    public static uint GetDefaultOutputId() => GetUInt(SystemObject, DefaultOutputDevice, ScopeGlobal);

    static uint[] GetDeviceIds()
    {
        var address = Address(Devices, ScopeGlobal);
        if (AudioObjectGetPropertyDataSize(SystemObject, ref address, 0, IntPtr.Zero, out var size) != NoError || size == 0)
            return [];

        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            if (AudioObjectGetPropertyData(SystemObject, ref address, 0, IntPtr.Zero, ref size, buffer) != NoError)
                return [];

            var ids = new int[size / sizeof(uint)];
            Marshal.Copy(buffer, ids, 0, ids.Length);
            return ids.Select(x => (uint)x).ToArray();
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    // Output-only devices report an empty stream list on the input scope, and input-only ones on the output scope.
    static bool HasStreams(uint id, AudioDeviceIo io)
    {
        var address = Address(Streams, io == AudioDeviceIo.Input ? ScopeInput : ScopeOutput);
        return AudioObjectGetPropertyDataSize(id, ref address, 0, IntPtr.Zero, out var size) == NoError && size > 0;
    }

    static uint GetUInt(uint objectId, uint selector, uint scope)
    {
        var address = Address(selector, scope);
        var size = (uint)sizeof(uint);
        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            return AudioObjectGetPropertyData(objectId, ref address, 0, IntPtr.Zero, ref size, buffer) == NoError
                ? (uint)Marshal.ReadInt32(buffer)
                : 0;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    // Name and UID come back as a CFStringRef the caller owns.
    static string? GetString(uint objectId, uint selector)
    {
        var address = Address(selector, ScopeGlobal);
        var size = (uint)IntPtr.Size;
        var buffer = Marshal.AllocHGlobal(IntPtr.Size);
        try
        {
            if (AudioObjectGetPropertyData(objectId, ref address, 0, IntPtr.Zero, ref size, buffer) != NoError)
                return null;

            var handle = Marshal.ReadIntPtr(buffer);
            return handle == IntPtr.Zero ? null : CFString.FromHandle(new NativeHandle(handle), true);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    static AudioDeviceType MapTransport(uint transport) => transport switch
    {
        0x626C746E => AudioDeviceType.BuiltInMic,         // 'bltn'
        0x75736220 => AudioDeviceType.Usb,                // 'usb '
        0x626C7565 or 0x626C6561 => AudioDeviceType.Bluetooth, // 'blue' / 'blea'
        0x68646D69 or 0x64707274 => AudioDeviceType.Hdmi,     // 'hdmi' / 'dprt'
        0x61697270 => AudioDeviceType.AirPlay,            // 'airp'
        _ => AudioDeviceType.Unknown
    };

    static PropertyAddress Address(uint selector, uint scope) => new() { Selector = selector, Scope = scope, Element = ElementMain };
}
#endif
