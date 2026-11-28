namespace SoundFork.Core.Engine;

/// <summary>
/// Thread-safe configuration state for a single mirrored output device.
/// </summary>
public sealed class OutputBranchConfig
{
    private float _volume = 1.0f;
    private int _muted;
    private int _delayMs;
    private int _enabled = 1;

    public OutputBranchConfig(string endpointId)
    {
        if (string.IsNullOrWhiteSpace(endpointId))
        {
            throw new ArgumentException("Endpoint ID cannot be empty.", nameof(endpointId));
        }

        EndpointId = endpointId;
    }

    public string EndpointId { get; }

    public float Volume
    {
        get => Volatile.Read(ref _volume);
        set => Volatile.Write(ref _volume, Math.Clamp(value, 0.0f, 1.0f));
    }

    public bool Muted
    {
        get => Volatile.Read(ref _muted) != 0;
        set => Volatile.Write(ref _muted, value ? 1 : 0);
    }

    public int DelayMs
    {
        get => Volatile.Read(ref _delayMs);
        set => Volatile.Write(ref _delayMs, Math.Clamp(value, 0, Dsp.DelayLine.MaxDelayMs));
    }

    public bool Enabled
    {
        get => Volatile.Read(ref _enabled) != 0;
        set => Volatile.Write(ref _enabled, value ? 1 : 0);
    }
}
