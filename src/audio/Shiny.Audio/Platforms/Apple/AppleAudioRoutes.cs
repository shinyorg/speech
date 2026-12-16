#if !MACOS
using AVFoundation;

namespace Shiny.Audio;

/// <summary>
/// The audio session's side of <see cref="AudioDevicePreference"/> on iOS and Mac Catalyst, where routing is by
/// preference rather than by device: the session's available ports are what "connected" means.
/// </summary>
static class AppleAudioRoutes
{
    /// <summary>The session's port for the first preferred microphone it has now, or null to keep the current route.</summary>
    public static AVAudioSessionPortDescription? FirstAvailableInput(AVAudioSession session, IReadOnlyList<AudioDevice> preferred)
    {
        var ports = session.AvailableInputs ?? [];
        return AudioDevicePreference.FirstConnected(preferred, device => ports.FirstOrDefault(p => p.UID == device.Id));
    }
}
#endif
