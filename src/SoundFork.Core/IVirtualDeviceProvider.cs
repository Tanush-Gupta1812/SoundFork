namespace SoundFork.Core;

/// <summary>
/// Abstraction over the virtual speaker endpoint used as SoundFork's capture source
/// (e.g., VB-CABLE in Phase 2, SoundFork Speaker driver in Phase 3).
/// </summary>
public interface IVirtualDeviceProvider
{
    string VirtualDeviceName { get; }

    bool SupportsDriverInstall { get; }

    AudioDeviceInfo? FindVirtualEndpoint(IReadOnlyList<AudioDeviceInfo> renderDevices);

    bool IsVirtualEndpoint(AudioDeviceInfo? device);
}
