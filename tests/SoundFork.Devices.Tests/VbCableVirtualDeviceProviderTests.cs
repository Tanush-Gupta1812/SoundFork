using SoundFork.Core;
using Xunit;

namespace SoundFork.Devices.Tests;

public sealed class VbCableVirtualDeviceProviderTests
{
    [Fact]
    public void FindVirtualEndpoint_MatchesVbCableInputOnly()
    {
        VbCableVirtualDeviceProvider provider = new();
        List<AudioDeviceInfo> devices =
        [
            new("id-1", "Speakers (Realtek(R) Audio)", DeviceTransportKind.BuiltIn, true, false, null),
            new("id-2", "CABLE Input (VB-Audio Virtual Cable)", DeviceTransportKind.Virtual, true, false, null),
            new("id-3", "Sony WH-1000XM5", DeviceTransportKind.Bluetooth, true, false, null)
        ];

        AudioDeviceInfo? found = provider.FindVirtualEndpoint(devices);
        Assert.NotNull(found);
        Assert.Equal("id-2", found.EndpointId);
        Assert.True(provider.IsVirtualEndpoint(found));
        Assert.False(provider.IsVirtualEndpoint(devices[0]));
    }
}
