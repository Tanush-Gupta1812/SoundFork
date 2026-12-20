using SoundFork.Core;

namespace SoundFork.Devices;

/// <summary>
/// Detects the open-source MIT-licensed Virtual-Audio-Driver ("Virtual Audio Driver") render endpoint.
/// </summary>
public sealed class VirtualAudioDriverProvider : IVirtualDeviceProvider
{
    public string VirtualDeviceName => "Virtual Audio Driver";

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

        return device.FriendlyName.Contains("Virtual Audio Driver", StringComparison.OrdinalIgnoreCase);
    }
}
