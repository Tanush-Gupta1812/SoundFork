using SoundFork.Core.Dsp;
using Xunit;

namespace SoundFork.Core.Tests;

public sealed class DelayLineTests
{
    [Fact]
    public void Delay100Ms_DelaysSignalByExactFrames()
    {
        int sampleRate = 1000; // 1 frame per ms for exact arithmetic
        DelayLine delay = new(sampleRate, channels: 1) { DelayMs = 100 };

        float[] block = new float[150];
        for (int i = 0; i < 150; i++)
        {
            block[i] = i + 1;
        }

        delay.Process(block, 150);

        for (int i = 0; i < 100; i++)
        {
            Assert.Equal(0.0f, block[i]);
        }

        for (int i = 100; i < 150; i++)
        {
            Assert.Equal((i - 100) + 1, block[i]);
        }
    }

    [Fact]
    public void DelayMs_ClampsToZeroAnd500()
    {
        DelayLine delay = new(48000, 2);
        delay.DelayMs = -50;
        Assert.Equal(0, delay.DelayMs);

        delay.DelayMs = 900;
        Assert.Equal(500, delay.DelayMs);
    }

    [Fact]
    public void ComputeDelays_DelaysFasterDevicesToMatchSlowest()
    {
        Dictionary<string, int> latencies = new()
        {
            ["laptop"] = 12,
            ["bluetooth"] = 180
        };

        Dictionary<string, int> delays = LatencyCompensationCalculator.ComputeDelays(latencies);
        Assert.Equal(168, delays["laptop"]);
        Assert.Equal(0, delays["bluetooth"]);
    }
}
