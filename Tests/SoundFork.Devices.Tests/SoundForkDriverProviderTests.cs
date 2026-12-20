using SoundFork.Core;
using Xunit;

namespace SoundFork.Devices.Tests;

public sealed class SoundForkDriverProviderTests
{
    [Fact]
    public void CompositeProvider_PrefersSoundForkSpeakerOverVbCable()
    {
        CompositeVirtualDeviceProvider provider = new(new(), new(), new());
        List<AudioDeviceInfo> devices =
        [
            new("vb-1", "CABLE Input (VB-Audio Virtual Cable)", DeviceTransportKind.Virtual, true, false, null),
            new("sf-1", "Speakers (SoundFork Speaker)", DeviceTransportKind.Virtual, true, false, null)
        ];

        AudioDeviceInfo? found = provider.FindVirtualEndpoint(devices);
        Assert.NotNull(found);
        Assert.Equal("sf-1", found.EndpointId);
    }
}
