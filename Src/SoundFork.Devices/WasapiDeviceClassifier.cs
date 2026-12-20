using SoundFork.Core;
using SoundFork.Devices.Interop;

namespace SoundFork.Devices;

/// <summary>
/// Classifies WASAPI endpoints by transport and detects Bluetooth HFP (hands-free mono) degradation.
/// </summary>
public static class WasapiDeviceClassifier
{
    public static DeviceTransportKind ClassifyTransport(
        uint formFactorValue,
        string? enumeratorName,
        string friendlyName)
    {
        if (!string.IsNullOrWhiteSpace(enumeratorName))
        {
            if (enumeratorName.Contains("BTH", StringComparison.OrdinalIgnoreCase))
            {
                return DeviceTransportKind.Bluetooth;
            }

            if (enumeratorName.Contains("USB", StringComparison.OrdinalIgnoreCase))
            {
                return DeviceTransportKind.Usb;
            }
        }

        if (friendlyName.Contains("VB-Audio", StringComparison.OrdinalIgnoreCase) ||
            friendlyName.Contains("SoundFork Speaker", StringComparison.OrdinalIgnoreCase) ||
            friendlyName.Contains("Virtual Audio Driver", StringComparison.OrdinalIgnoreCase))
        {
            return DeviceTransportKind.Virtual;
        }

        EndpointFormFactor formFactor = (EndpointFormFactor)formFactorValue;
        return formFactor switch
        {
            EndpointFormFactor.DigitalAudioDisplayDevice => DeviceTransportKind.Hdmi,
            EndpointFormFactor.Headphones or EndpointFormFactor.LineLevel => DeviceTransportKind.Wired,
            EndpointFormFactor.Speakers => DeviceTransportKind.BuiltIn,
            _ => DeviceTransportKind.Unknown
        };
    }

    public static bool IsHandsFreeProfile(
        DeviceTransportKind transport,
        uint formFactorValue,
        AudioFormat? mixFormat,
        string friendlyName)
    {
        if (transport != DeviceTransportKind.Bluetooth)
        {
            return false;
        }

        if ((EndpointFormFactor)formFactorValue == EndpointFormFactor.Headset)
        {
            return true;
        }

        if (friendlyName.Contains("Hands-Free", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (mixFormat is { } fmt && (fmt.Channels == 1 || fmt.SampleRate <= 16000))
        {
            return true;
        }

        return false;
    }
}
