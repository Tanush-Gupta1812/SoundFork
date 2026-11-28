using SoundFork.Core;
using Xunit;

namespace SoundFork.Devices.Tests;

public sealed class WasapiDeviceClassifierTests
{
    [Fact]
    public void ClassifyTransport_IdentifiesBluetoothUsbHdmiAndVirtual()
    {
        Assert.Equal(DeviceTransportKind.Bluetooth, WasapiDeviceClassifier.ClassifyTransport(3, "BTHENUM", "Sony WH-1000XM5"));
        Assert.Equal(DeviceTransportKind.Usb, WasapiDeviceClassifier.ClassifyTransport(1, "USB", "USB DAC"));
        Assert.Equal(DeviceTransportKind.Hdmi, WasapiDeviceClassifier.ClassifyTransport(9, "HDAUDIO", "LG Monitor"));
        Assert.Equal(DeviceTransportKind.Virtual, WasapiDeviceClassifier.ClassifyTransport(1, "ROOT", "VB-Audio Virtual Cable"));
    }

    [Fact]
    public void IsHandsFreeProfile_DetectsMonoAndHeadsetBluetooth()
    {
        AudioFormat hfpFormat = new(16000, 1, 16, IsFloat: false);
        AudioFormat a2dpFormat = new(48000, 2, 32, IsFloat: true);

        Assert.True(WasapiDeviceClassifier.IsHandsFreeProfile(DeviceTransportKind.Bluetooth, 5, a2dpFormat, "Headphones"));
        Assert.True(WasapiDeviceClassifier.IsHandsFreeProfile(DeviceTransportKind.Bluetooth, 3, hfpFormat, "Headphones"));
        Assert.False(WasapiDeviceClassifier.IsHandsFreeProfile(DeviceTransportKind.Bluetooth, 3, a2dpFormat, "Sony WH-1000XM5 Stereo"));
    }
}
