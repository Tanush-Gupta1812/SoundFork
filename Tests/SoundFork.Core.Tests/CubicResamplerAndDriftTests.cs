using SoundFork.Core.Dsp;
using Xunit;

namespace SoundFork.Core.Tests;

public sealed class CubicResamplerAndDriftTests
{
    [Fact]
    public void Resample44100To48000_ProducesCleanContinuousWaveform()
    {
        SpscFloatRingBuffer ring = new(8192, 1);
        double srcRate = 44100.0;
        double dstRate = 48000.0;
        double freq = 440.0;

        float[] input = new float[4410];
        for (int i = 0; i < input.Length; i++)
        {
            input[i] = MathF.Sin((float)(2.0 * Math.PI * freq * i / srcRate));
        }

        ring.Write(input);
        CubicResampler resampler = new(1);
        float[] output = new float[4000];
        int produced = resampler.PullFromRing(ring, output, 4000, srcRate / dstRate);

        Assert.Equal(4000, produced);
        for (int i = 0; i < produced; i++)
        {
            Assert.False(float.IsNaN(output[i]));
            Assert.InRange(output[i], -1.05f, 1.05f);
        }
    }

    [Fact]
    public void DriftController_ConvergesUnderClockSkew()
    {
        DriftController controller = new();
        int targetFill = 2160; // 45 ms at 48 kHz
        double currentFill = targetFill;

        // Simulate capture clock running +200 ppm faster than render clock
        for (int tick = 0; tick < 500; tick++)
        {
            double stepRatio = controller.Update((int)Math.Round(currentFill), targetFill);
            currentFill += 480.0 * 1.0002 - (480.0 * stepRatio);
        }

        Assert.InRange(currentFill, targetFill - 100, targetFill + 100);
        Assert.InRange(controller.CurrentDriftPpm, 100.0, 300.0);
    }

    [Fact]
    public void DriftController_ConvergesUnderLargeBluetoothSkew()
    {
        DriftController controller = new();
        int targetFill = 4080; // 85 ms at 48 kHz (Balanced target)
        double currentFill = targetFill;

        // Simulate a Bluetooth speaker clock running 1500 ppm slower than capture
        for (int tick = 0; tick < 2000; tick++)
        {
            double stepRatio = controller.Update((int)Math.Round(currentFill), targetFill);
            currentFill += 1920.0 * 1.0015 - (1920.0 * stepRatio);
        }

        Assert.InRange(currentFill, targetFill - 150, targetFill + 150);
        Assert.InRange(controller.CurrentDriftPpm, 1300.0, 1700.0);
    }
}
