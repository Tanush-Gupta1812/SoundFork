using SoundFork.Core;
using Xunit;

namespace SoundFork.Devices.Tests;

public sealed class VirtualAudioDriverProviderTests
{
    [Fact]
    public void FindVirtualEndpoint_MatchesVirtualAudioDriverEndpoint()
    {
        VirtualAudioDriverProvider provider = new();
        List<AudioDeviceInfo> devices =
        [
            new("id-1", "Speakers (Realtek(R) Audio)", DeviceTransportKind.BuiltIn, true, false, null),
            new("id-2", "Speakers (Virtual Audio Driver)", DeviceTransportKind.Virtual, true, false, null)
        ];

        AudioDeviceInfo? found = provider.FindVirtualEndpoint(devices);
        Assert.NotNull(found);
        Assert.Equal("id-2", found.EndpointId);
        Assert.True(provider.IsVirtualEndpoint(found));
    }

    [Fact]
    public void CompositeProvider_PrefersSoundForkSpeakerThenVirtualAudioDriverThenVbCable()
    {
        CompositeVirtualDeviceProvider provider = new(new(), new(), new());
        List<AudioDeviceInfo> withoutSoundFork =
        [
            new("vb-1", "CABLE Input (VB-Audio Virtual Cable)", DeviceTransportKind.Virtual, true, false, null),
            new("vad-1", "Speakers (Virtual Audio Driver)", DeviceTransportKind.Virtual, true, false, null)
        ];

        AudioDeviceInfo? found = provider.FindVirtualEndpoint(withoutSoundFork);
        Assert.NotNull(found);
        Assert.Equal("vad-1", found.EndpointId);
    }
}
