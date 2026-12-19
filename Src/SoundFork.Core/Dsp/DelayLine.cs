namespace SoundFork.Core.Dsp;

/// <summary>
/// Pre-allocated circular delay line supporting 0 to 500 ms per output device.
/// </summary>
public sealed class DelayLine
{
    public const int MaxDelayMs = 500;

    private readonly float[] _buffer;
    private readonly int _capacityFrames;
    private readonly int _sampleRate;
    private readonly int _channels;
    private int _writeIndex;
    private int _delayMs;

    public DelayLine(int sampleRate, int channels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channels);

        _sampleRate = sampleRate;
        _channels = channels;
        _capacityFrames = ((sampleRate * MaxDelayMs) / 1000) + 1;
        _buffer = new float[_capacityFrames * channels];
    }

    public int DelayMs
    {
        get => Volatile.Read(ref _delayMs);
        set => Volatile.Write(ref _delayMs, Math.Clamp(value, 0, MaxDelayMs));
    }

    public void Reset()
    {
        Array.Clear(_buffer);
        _writeIndex = 0;
    }

    public void Process(Span<float> interleavedFrames, int frameCount)
    {
        int delayFrames = (_sampleRate * Volatile.Read(ref _delayMs)) / 1000;
        if (delayFrames > _capacityFrames - 1)
        {
            delayFrames = _capacityFrames - 1;
        }

        for (int f = 0; f < frameCount; f++)
        {
            int readIndex = _writeIndex - delayFrames;
            if (readIndex < 0)
            {
                readIndex += _capacityFrames;
            }

            int frameOffset = f * _channels;
            int writeOffset = _writeIndex * _channels;
            int readOffset = readIndex * _channels;

            if (delayFrames == 0)
            {
                for (int ch = 0; ch < _channels; ch++)
                {
                    _buffer[writeOffset + ch] = interleavedFrames[frameOffset + ch];
                }
            }
            else
            {
                for (int ch = 0; ch < _channels; ch++)
                {
                    float input = interleavedFrames[frameOffset + ch];
                    interleavedFrames[frameOffset + ch] = _buffer[readOffset + ch];
                    _buffer[writeOffset + ch] = input;
                }
            }

            _writeIndex++;
            if (_writeIndex >= _capacityFrames)
            {
                _writeIndex = 0;
            }
        }
    }
}
