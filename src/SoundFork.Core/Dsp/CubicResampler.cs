namespace SoundFork.Core.Dsp;

/// <summary>
/// Streaming 4-point Catmull-Rom cubic resampler for interleaved multi-channel float audio.
/// Allocates only during construction; <see cref="PullFromRing"/> is allocation-free.
/// </summary>
public sealed class CubicResampler
{
    private readonly int _channels;
    private readonly float[] _history; // 4 frames * _channels
    private readonly float[] _scratchFrame;
    private double _phase;
    private bool _primed;

    public CubicResampler(int channels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channels);

        _channels = channels;
        _history = new float[4 * channels];
        _scratchFrame = new float[channels];
    }

    public void Reset()
    {
        Array.Clear(_history);
        _phase = 0.0;
        _primed = false;
    }

    public int PullFromRing(
        SpscFloatRingBuffer ring,
        Span<float> outputInterleaved,
        int outputFramesRequested,
        double stepRatio)
    {
        if (outputFramesRequested <= 0)
        {
            return 0;
        }

        if (!_primed)
        {
            if (ring.AvailableReadFrames < 4)
            {
                outputInterleaved.Slice(0, outputFramesRequested * _channels).Clear();
                return 0;
            }

            for (int i = 0; i < 4; i++)
            {
                ring.TryReadSingleFrame(_scratchFrame);
                _scratchFrame.CopyTo(_history.AsSpan(i * _channels, _channels));
            }

            _phase = 1.0;
            _primed = true;
        }

        int produced = 0;
        for (int f = 0; f < outputFramesRequested; f++)
        {
            while (_phase >= 2.0)
            {
                if (!ring.TryReadSingleFrame(_scratchFrame))
                {
                    // Hold last sample on underrun to avoid clicks
                    int remainingSamples = (outputFramesRequested - produced) * _channels;
                    if (remainingSamples > 0)
                    {
                        outputInterleaved.Slice(produced * _channels, remainingSamples).Clear();
                    }

                    return produced;
                }

                ShiftHistory(_scratchFrame);
                _phase -= 1.0;
            }

            double t = _phase - 1.0;
            int outBase = f * _channels;
            for (int ch = 0; ch < _channels; ch++)
            {
                float y0 = _history[ch];
                float y1 = _history[_channels + ch];
                float y2 = _history[2 * _channels + ch];
                float y3 = _history[3 * _channels + ch];
                outputInterleaved[outBase + ch] = CatmullRom(y0, y1, y2, y3, (float)t);
            }

            _phase += stepRatio;
            produced++;
        }

        return produced;
    }

    private void ShiftHistory(ReadOnlySpan<float> nextFrame)
    {
        int ch = _channels;
        Array.Copy(_history, ch, _history, 0, 3 * ch);
        nextFrame.CopyTo(_history.AsSpan(3 * ch, ch));
    }

    private static float CatmullRom(float y0, float y1, float y2, float y3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (
            (2.0f * y1) +
            (-y0 + y2) * t +
            (2.0f * y0 - 5.0f * y1 + 4.0f * y2 - y3) * t2 +
            (-y0 + 3.0f * y1 - 3.0f * y2 + y3) * t3);
    }
}
