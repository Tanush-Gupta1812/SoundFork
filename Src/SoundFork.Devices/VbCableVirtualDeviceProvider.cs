using SoundFork.Core;

namespace SoundFork.Devices;

/// <summary>
/// Detects a user-installed VB-Audio Virtual Cable ("CABLE Input") render endpoint.
/// SoundFork does not bundle or redistribute VB-CABLE.
/// </summary>
public sealed class VbCableVirtualDeviceProvider : IVirtualDeviceProvider
{
    public string VirtualDeviceName => "CABLE Input (VB-Audio Virtual Cable)";

    public bool SupportsDriverInstall => false;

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

        return device.FriendlyName.Contains("CABLE Input", StringComparison.OrdinalIgnoreCase) ||
               device.FriendlyName.Contains("VB-Audio Virtual Cable", StringComparison.OrdinalIgnoreCase);
    }
}
