using SoundFork.Core.Dsp;
using Xunit;

namespace SoundFork.Core.Tests;

public sealed class AcousticChirpAnalyzerTests
{
    [Fact]
    public void FindPeakLatencyMs_DetectsExactOffsetEvenWithNoise()
    {
        const int sampleRate = 48000;
        const int expectedDelayMs = 173;
        float[] chirp = AcousticChirpAnalyzer.GenerateChirp(sampleRate);

        float[] recording = new float[sampleRate]; // 1 second
        Random rng = new(42);
        for (int i = 0; i < recording.Length; i++)
        {
            recording[i] = (float)((rng.NextDouble() * 2.0 - 1.0) * 0.04);
        }

        int insertAt = (expectedDelayMs * sampleRate) / 1000;
        for (int i = 0; i < chirp.Length; i++)
        {
            recording[insertAt + i] += chirp[i] * 0.5f;
        }

        int? detected = AcousticChirpAnalyzer.FindPeakLatencyMs(
            recording,
            sampleRate,
            chirp,
            minLatencyMs: 5,
            maxLatencyMs: 580,
            out double confidence);

        Assert.NotNull(detected);
        Assert.InRange(detected.Value, expectedDelayMs - 1, expectedDelayMs + 1);
        Assert.True(confidence > 0.7);
    }

    [Fact]
    public void FindPeakLatencyMs_ReturnsNullOnSilenceOrUncorrelatedNoise()
    {
        const int sampleRate = 48000;
        float[] chirp = AcousticChirpAnalyzer.GenerateChirp(sampleRate);
        float[] silent = new float[sampleRate];

        Assert.Null(AcousticChirpAnalyzer.FindPeakLatencyMs(silent, sampleRate, chirp, 5, 580, out _));

        float[] noise = new float[sampleRate];
        Random rng = new(123);
        for (int i = 0; i < noise.Length; i++)
        {
            noise[i] = (float)((rng.NextDouble() * 2.0 - 1.0) * 0.2);
        }

        Assert.Null(AcousticChirpAnalyzer.FindPeakLatencyMs(noise, sampleRate, chirp, 5, 580, out _));
    }

    [Fact]
    public void ComputeMedian_HandlesOddAndEvenCounts()
    {
        Assert.Equal(150, AcousticChirpAnalyzer.ComputeMedian([210, 140, 150]));
        Assert.Equal(160, AcousticChirpAnalyzer.ComputeMedian([140, 180]));
    }
}
