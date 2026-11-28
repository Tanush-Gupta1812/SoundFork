namespace SoundFork.Core.Dsp;

/// <summary>
/// Lock-free peak level meter updated on the render thread and read by UI/CLI polling.
/// </summary>
public sealed class LevelMeter
{
    private const float DecayFactor = 0.85f;
    private float _peakLevel;

    public float PeakLevel => Volatile.Read(ref _peakLevel);

    public void Process(ReadOnlySpan<float> interleavedSamples)
    {
        float blockPeak = 0.0f;
        for (int i = 0; i < interleavedSamples.Length; i++)
        {
            float abs = MathF.Abs(interleavedSamples[i]);
            if (abs > blockPeak)
            {
                blockPeak = abs;
            }
        }

        float prev = Volatile.Read(ref _peakLevel);
        float next = blockPeak >= prev ? blockPeak : prev * DecayFactor;
        if (next < 0.0001f)
        {
            next = 0.0f;
        }

        Volatile.Write(ref _peakLevel, Math.Clamp(next, 0.0f, 1.0f));
    }

    public void Reset()
    {
        Volatile.Write(ref _peakLevel, 0.0f);
    }
}
