namespace Shiny.Audio;

/// <summary>
/// The one rule every capture and playback path uses to choose a device from a preference list: the first device in
/// the list that is connected now, or <c>null</c> for the system default when none of them is (or the list is empty).
/// </summary>
/// <remarks>
/// Options carry the list as <c>InputDevices</c> / <c>OutputDevices</c>. Where an option also has a single device
/// (<see cref="AudioCaptureOptions.InputDevice"/>, kept for code written before the list), the list wins when it has
/// any entry, and the single device is otherwise treated as a one-item list (see <see cref="Ordered"/>).
/// </remarks>
public static class AudioDevicePreference
{
    /// <summary>
    /// The preference list an option describes: <paramref name="devices"/> when it has any entry, else
    /// <paramref name="device"/> as a one-item list, else empty (the system default).
    /// </summary>
    public static IReadOnlyList<AudioDevice> Ordered(IReadOnlyList<AudioDevice>? devices, AudioDevice? device = null)
    {
        if (devices is { Count: > 0 })
            return devices;
        return device == null ? [] : [device];
    }

    /// <summary>
    /// The first preferred device that appears (by <see cref="AudioDevice.Id"/>) among those connected now, as the
    /// connected list reports it; <c>null</c> for the system default.
    /// </summary>
    public static AudioDevice? FirstConnected(IReadOnlyList<AudioDevice> preferred, IReadOnlyList<AudioDevice> connected)
        => FirstConnected<AudioDevice>(preferred, device => connected.FirstOrDefault(c => c.Id == device.Id));

    /// <summary>
    /// The first preferred device the platform still finds, by asking <paramref name="isConnected"/> of each in turn;
    /// <c>null</c> for the system default.
    /// </summary>
    public static AudioDevice? FirstConnected(IReadOnlyList<AudioDevice> preferred, Func<AudioDevice, bool> isConnected)
        => preferred.FirstOrDefault(isConnected);

    /// <summary>
    /// The platform's own handle for the first preferred device it still finds (an <c>AVAudioSessionPortDescription</c>,
    /// an <c>AudioDeviceInfo</c>), looked up by <paramref name="find"/> in turn; <c>null</c> for the system default.
    /// </summary>
    public static T? FirstConnected<T>(IReadOnlyList<AudioDevice> preferred, Func<AudioDevice, T?> find) where T : class
    {
        foreach (var device in preferred)
        {
            var found = find(device);
            if (found != null)
                return found;
        }
        return null;
    }

    /// <summary>As <see cref="FirstConnected{T}(IReadOnlyList{AudioDevice}, Func{AudioDevice, T})"/>, for a lookup that is asynchronous (Windows' device enumeration).</summary>
    public static async Task<T?> FirstConnectedAsync<T>(IReadOnlyList<AudioDevice> preferred, Func<AudioDevice, Task<T?>> find) where T : class
    {
        foreach (var device in preferred)
        {
            var found = await find(device).ConfigureAwait(false);
            if (found != null)
                return found;
        }
        return null;
    }
}
