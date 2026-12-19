using SoundFork.Core.Dsp;
using Xunit;

namespace SoundFork.Core.Tests;

public sealed class SpscFloatRingBufferTests
{
    [Fact]
    public void WriteAndRead_WrapAround_PreservesExactSamples()
    {
        SpscFloatRingBuffer ring = new(minCapacityFrames: 8, channels: 2);
        float[] first = [1f, -1f, 2f, -2f, 3f, -3f, 4f, -4f, 5f, -5f];
        Assert.Equal(5, ring.Write(first));

        float[] readFirst = new float[6];
        Assert.Equal(3, ring.Read(readFirst));
        Assert.Equal([1f, -1f, 2f, -2f, 3f, -3f], readFirst);

        // Write 6 more frames to force wrap-around across capacity=8
        float[] second = [6f, -6f, 7f, -7f, 8f, -8f, 9f, -9f, 10f, -10f, 11f, -11f];
        Assert.Equal(6, ring.Write(second));
        Assert.Equal(8, ring.AvailableReadFrames);

        float[] readAll = new float[16];
        Assert.Equal(8, ring.Read(readAll));
        Assert.Equal(
            [4f, -4f, 5f, -5f, 6f, -6f, 7f, -7f, 8f, -8f, 9f, -9f, 10f, -10f, 11f, -11f],
            readAll);
    }

    [Fact]
    public void WriteWhenFull_IncrementsOverrunCount()
    {
        SpscFloatRingBuffer ring = new(minCapacityFrames: 4, channels: 1);
        Assert.Equal(4, ring.Write([1f, 2f, 3f, 4f]));
        Assert.Equal(0, ring.Write([5f]));
        Assert.Equal(1, ring.OverrunCount);
    }

    [Fact]
    public void ReadWhenEmpty_IncrementsUnderrunCount()
    {
        SpscFloatRingBuffer ring = new(minCapacityFrames: 4, channels: 1);
        float[] dst = new float[2];
        Assert.Equal(0, ring.Read(dst));
        Assert.Equal(1, ring.UnderrunCount);
    }

    [Fact]
    public void DiscardFrames_SkipsOldestFramesAndKeepsNewest()
    {
        SpscFloatRingBuffer ring = new(minCapacityFrames: 8, channels: 1);
        Assert.Equal(6, ring.Write([1f, 2f, 3f, 4f, 5f, 6f]));

        int discarded = ring.DiscardFrames(4);
        Assert.Equal(4, discarded);
        Assert.Equal(2, ring.AvailableReadFrames);

        float[] dst = new float[2];
        Assert.Equal(2, ring.Read(dst));
        Assert.Equal([5f, 6f], dst);
    }
}
