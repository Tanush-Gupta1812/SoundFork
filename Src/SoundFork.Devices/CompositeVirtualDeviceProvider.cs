using SoundFork.Core;

namespace SoundFork.Devices;

/// <summary>
/// Prefers the native SoundFork Speaker driver, then Virtual-Audio-Driver (MIT), then VB-CABLE.
/// </summary>
public sealed class CompositeVirtualDeviceProvider(
    SoundForkDriverProvider primaryProvider,
    VirtualAudioDriverProvider openSourceProvider,
    VbCableVirtualDeviceProvider fallbackProvider) : IVirtualDeviceProvider
{
    public string VirtualDeviceName => primaryProvider.VirtualDeviceName;

    public bool SupportsDriverInstall => true;

    public AudioDeviceInfo? FindVirtualEndpoint(IReadOnlyList<AudioDeviceInfo> renderDevices)
    {
        return primaryProvider.FindVirtualEndpoint(renderDevices)
            ?? openSourceProvider.FindVirtualEndpoint(renderDevices)
            ?? fallbackProvider.FindVirtualEndpoint(renderDevices);
    }

    public bool IsVirtualEndpoint(AudioDeviceInfo? device)
    {
        return primaryProvider.IsVirtualEndpoint(device)
            || openSourceProvider.IsVirtualEndpoint(device)
            || fallbackProvider.IsVirtualEndpoint(device);
    }
}
