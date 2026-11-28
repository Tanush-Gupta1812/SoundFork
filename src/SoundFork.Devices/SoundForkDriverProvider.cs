using SoundFork.Core;

namespace SoundFork.Devices;

/// <summary>
/// Detects the dedicated Phase 3 "SoundFork Speaker" virtual audio driver endpoint.
/// </summary>
public sealed class SoundForkDriverProvider : IVirtualDeviceProvider
{
    public string VirtualDeviceName => "SoundFork Speaker";

    public bool SupportsDriverInstall => true;

    public AudioDeviceInfo? FindVirtualEndpoint(IReadOnlyList<AudioDeviceInfo> renderDevices)
    {
        ArgumentNullException.ThrowIfNull(renderDevices);

        foreach (AudioDeviceInfo device in renderDevices)
        {
            if (IsVirtualEndpoint(device))
            {
                return device;
            }
        }

        return null;
    }

    public bool IsVirtualEndpoint(AudioDeviceInfo? device)
    {
        if (device is null)
        {
            return false;
        }

        return device.FriendlyName.Contains("SoundFork Speaker", StringComparison.OrdinalIgnoreCase);
    }
}
