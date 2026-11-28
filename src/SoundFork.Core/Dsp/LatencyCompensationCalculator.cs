namespace SoundFork.Core.Dsp;

/// <summary>
/// Computes per-device delay offsets (0-500 ms) so faster devices match the slowest device.
/// </summary>
public static class LatencyCompensationCalculator
{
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
