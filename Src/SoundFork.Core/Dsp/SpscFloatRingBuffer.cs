namespace SoundFork.Core.Dsp;

/// <summary>
/// Lock-free single-producer, single-consumer (SPSC) ring buffer for interleaved float audio frames.
/// </summary>
public sealed class SpscFloatRingBuffer
{
    private readonly float[] _buffer;
    private readonly int _capacityMask;
    private readonly int _channels;
    private long _writeFrame;
    private long _readFrame;
    private long _overrunCount;
    private long _underrunCount;

    public SpscFloatRingBuffer(int minCapacityFrames, int channels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minCapacityFrames);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channels);

        int capacity = 1;
        while (capacity < minCapacityFrames)
        {
            capacity <<= 1;
        }

        CapacityFrames = capacity;
        _capacityMask = capacity - 1;
        _channels = channels;
        _buffer = new float[capacity * channels];
    }

    public int CapacityFrames { get; }

    public int Channels => _channels;

    public long OverrunCount => Volatile.Read(ref _overrunCount);

    public long UnderrunCount => Volatile.Read(ref _underrunCount);

    public int AvailableReadFrames
    {
        get
        {
            long write = Volatile.Read(ref _writeFrame);
            long read = Volatile.Read(ref _readFrame);
            long available = write - read;
            return available > CapacityFrames ? CapacityFrames : (int)Math.Max(0, available);
        }
    }

    public int AvailableWriteFrames
    {
        get
        {
            long write = Volatile.Read(ref _writeFrame);
            long read = Volatile.Read(ref _readFrame);
            long used = write - read;
            long free = CapacityFrames - used;
            return free < 0 ? 0 : (int)free;
        }
    }

    public int Write(ReadOnlySpan<float> interleavedFrames)
    {
        int frameCount = interleavedFrames.Length / _channels;
        if (frameCount <= 0)
        {
            return 0;
        }

        long write = Volatile.Read(ref _writeFrame);
        long read = Volatile.Read(ref _readFrame);
        int free = CapacityFrames - (int)(write - read);
        if (free <= 0)
        {
            Interlocked.Increment(ref _overrunCount);
            return 0;
        }

        int toWrite = frameCount <= free ? frameCount : free;
        if (toWrite < frameCount)
        {
            Interlocked.Increment(ref _overrunCount);
        }

        int startIdx = (int)(write & _capacityMask);
        int firstPart = Math.Min(toWrite, CapacityFrames - startIdx);
        interleavedFrames.Slice(0, firstPart * _channels)
            .CopyTo(_buffer.AsSpan(startIdx * _channels, firstPart * _channels));

        int remaining = toWrite - firstPart;
        if (remaining > 0)
        {
            interleavedFrames.Slice(firstPart * _channels, remaining * _channels)
                .CopyTo(_buffer.AsSpan(0, remaining * _channels));
        }

        Volatile.Write(ref _writeFrame, write + toWrite);
        return toWrite;
    }

    public int Read(Span<float> destinationInterleaved)
    {
        int requestedFrames = destinationInterleaved.Length / _channels;
        if (requestedFrames <= 0)
        {
            return 0;
        }

        long write = Volatile.Read(ref _writeFrame);
        long read = Volatile.Read(ref _readFrame);
        int available = (int)(write - read);
        if (available <= 0)
        {
            Interlocked.Increment(ref _underrunCount);
            return 0;
        }

        int toRead = requestedFrames <= available ? requestedFrames : available;
        if (toRead < requestedFrames)
        {
            Interlocked.Increment(ref _underrunCount);
        }

        int startIdx = (int)(read & _capacityMask);
        int firstPart = Math.Min(toRead, CapacityFrames - startIdx);
        _buffer.AsSpan(startIdx * _channels, firstPart * _channels)
            .CopyTo(destinationInterleaved.Slice(0, firstPart * _channels));

        int remaining = toRead - firstPart;
        if (remaining > 0)
        {
            _buffer.AsSpan(0, remaining * _channels)
                .CopyTo(destinationInterleaved.Slice(firstPart * _channels, remaining * _channels));
        }

        Volatile.Write(ref _readFrame, read + toRead);
        return toRead;
    }

    public int DiscardFrames(int frameCount)
    {
        if (frameCount <= 0)
        {
            return 0;
        }

        long write = Volatile.Read(ref _writeFrame);
        long read = Volatile.Read(ref _readFrame);
        int available = (int)(write - read);
        if (available <= 0)
        {
            return 0;
        }

        int toDiscard = frameCount <= available ? frameCount : available;
        Volatile.Write(ref _readFrame, read + toDiscard);
        return toDiscard;
    }

    public bool TryReadSingleFrame(Span<float> destinationFrame)
    {
        long write = Volatile.Read(ref _writeFrame);
        long read = Volatile.Read(ref _readFrame);
        if (write - read <= 0)
        {
            return false;
        }

        int idx = (int)(read & _capacityMask) * _channels;
        _buffer.AsSpan(idx, _channels).CopyTo(destinationFrame);
        Volatile.Write(ref _readFrame, read + 1);
        return true;
    }

    public void Reset()
    {
        long write = Volatile.Read(ref _writeFrame);
        Volatile.Write(ref _readFrame, write);
    }
}
