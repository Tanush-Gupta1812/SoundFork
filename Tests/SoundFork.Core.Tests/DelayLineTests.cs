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

    [Fact]
    public void ComputeEffectiveLatencyMs_AppliesTransportBaselinesAndClamping()
    {
        Assert.Equal(160, LatencyCompensationCalculator.ComputeEffectiveLatencyMs(10, DeviceTransportKind.Bluetooth, isHandsFreeWarning: false));
        Assert.Equal(80, LatencyCompensationCalculator.ComputeEffectiveLatencyMs(10, DeviceTransportKind.Bluetooth, isHandsFreeWarning: true));
        Assert.Equal(220, LatencyCompensationCalculator.ComputeEffectiveLatencyMs(220, DeviceTransportKind.Bluetooth, isHandsFreeWarning: false));
        Assert.Equal(35, LatencyCompensationCalculator.ComputeEffectiveLatencyMs(10, DeviceTransportKind.Hdmi, isHandsFreeWarning: false));
        Assert.Equal(15, LatencyCompensationCalculator.ComputeEffectiveLatencyMs(5, DeviceTransportKind.Usb, isHandsFreeWarning: false));
        Assert.Equal(12, LatencyCompensationCalculator.ComputeEffectiveLatencyMs(12, DeviceTransportKind.BuiltIn, isHandsFreeWarning: false));
        Assert.Equal(0, LatencyCompensationCalculator.ComputeEffectiveLatencyMs(-20, DeviceTransportKind.Wired, isHandsFreeWarning: false));
        Assert.Equal(500, LatencyCompensationCalculator.ComputeEffectiveLatencyMs(800, DeviceTransportKind.Bluetooth, isHandsFreeWarning: false));
    }

    [Fact]
    public void ComputeDelays_WithTransportBaselines_CompensatesBuiltInForBluetooth()
    {
        Dictionary<string, int> latencies = new()
        {
            ["builtin"] = LatencyCompensationCalculator.ComputeEffectiveLatencyMs(12, DeviceTransportKind.BuiltIn, false),
            ["bluetooth"] = LatencyCompensationCalculator.ComputeEffectiveLatencyMs(10, DeviceTransportKind.Bluetooth, false)
        };

        Dictionary<string, int> delays = LatencyCompensationCalculator.ComputeDelays(latencies);
        Assert.Equal(148, delays["builtin"]);
        Assert.Equal(0, delays["bluetooth"]);
    }

    [Fact]
    public void ShouldAutoEstimateOnSelection_OnlyWhenTwoOrMoreAndAllZero()
    {
        Assert.False(LatencyCompensationCalculator.ShouldAutoEstimateOnSelection([]));
        Assert.False(LatencyCompensationCalculator.ShouldAutoEstimateOnSelection([0]));
        Assert.True(LatencyCompensationCalculator.ShouldAutoEstimateOnSelection([0, 0]));
        Assert.True(LatencyCompensationCalculator.ShouldAutoEstimateOnSelection([0, 0, 0]));
        Assert.False(LatencyCompensationCalculator.ShouldAutoEstimateOnSelection([0, 140]));
    }
}
