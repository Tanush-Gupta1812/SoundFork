using SoundFork.Core;

namespace SoundFork.Devices;

/// <summary>
/// Prefers the native SoundFork Speaker driver (Phase 3) and falls back to VB-CABLE (Phase 2) if present.
/// </summary>
public sealed class CompositeVirtualDeviceProvider(
    SoundForkDriverProvider primaryProvider,
    VbCableVirtualDeviceProvider fallbackProvider) : IVirtualDeviceProvider
{
    public string VirtualDeviceName => primaryProvider.VirtualDeviceName;

    public bool SupportsDriverInstall => true;

    public AudioDeviceInfo? FindVirtualEndpoint(IReadOnlyList<AudioDeviceInfo> renderDevices)
    {
        return primaryProvider.FindVirtualEndpoint(renderDevices)
            ?? fallbackProvider.FindVirtualEndpoint(renderDevices);
    }

    public bool IsVirtualEndpoint(AudioDeviceInfo? device)
    {
        return primaryProvider.IsVirtualEndpoint(device)
            || fallbackProvider.IsVirtualEndpoint(device);
    }
}
