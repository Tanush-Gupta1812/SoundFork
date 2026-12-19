namespace SoundFork.Core.Dsp;

/// <summary>
/// Computes per-device delay offsets (0-500 ms) so faster devices match the slowest device.
/// </summary>
public static class LatencyCompensationCalculator
{
    public static int EstimateTransportBaselineMs(DeviceTransportKind transport, bool isHandsFreeWarning) => transport switch
    {
        DeviceTransportKind.Bluetooth => isHandsFreeWarning ? 80 : 160,
        DeviceTransportKind.Hdmi => 35,
        DeviceTransportKind.Usb => 15,
        _ => 0
    };

    public static int ComputeEffectiveLatencyMs(int wasapiReportedMs, DeviceTransportKind transport, bool isHandsFreeWarning)
    {
        int sanitizedReported = Math.Max(0, wasapiReportedMs);
        int baseline = EstimateTransportBaselineMs(transport, isHandsFreeWarning);
        return Math.Clamp(Math.Max(sanitizedReported, baseline), 0, DelayLine.MaxDelayMs);
    }

    public static bool ShouldAutoEstimateOnSelection(IReadOnlyList<int> selectedConnectedDelaysMs)
    {
        ArgumentNullException.ThrowIfNull(selectedConnectedDelaysMs);
        if (selectedConnectedDelaysMs.Count < 2)
        {
            return false;
        }

        foreach (int delayMs in selectedConnectedDelaysMs)
        {
            if (delayMs > 0)
            {
                return false;
            }
        }

        return true;
    }

    public static Dictionary<string, int> ComputeDelays(IReadOnlyDictionary<string, int> deviceLatenciesMs)
    {
        ArgumentNullException.ThrowIfNull(deviceLatenciesMs);

        Dictionary<string, int> result = new(StringComparer.OrdinalIgnoreCase);
        if (deviceLatenciesMs.Count == 0)
        {
            return result;
        }

        int maxLatency = 0;
        foreach (int latency in deviceLatenciesMs.Values)
        {
            if (latency > maxLatency)
            {
                maxLatency = latency;
            }
        }

        foreach (KeyValuePair<string, int> kvp in deviceLatenciesMs)
        {
            int delta = Math.Clamp(maxLatency - Math.Max(0, kvp.Value), 0, DelayLine.MaxDelayMs);
            result[kvp.Key] = delta;
        }

        return result;
    }
}
