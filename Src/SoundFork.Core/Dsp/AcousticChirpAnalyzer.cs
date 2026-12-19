namespace SoundFork.Core.Dsp;

/// <summary>
/// Generates Hann-windowed logarithmic sine-sweep chirps and locates their arrival offset
/// in microphone recordings using normalized cross-correlation.
/// </summary>
public static class AcousticChirpAnalyzer
{
    public const int DefaultDurationMs = 40;
    public const double DefaultStartFreqHz = 1200.0;
    public const double DefaultEndFreqHz = 3600.0;

    public static float[] GenerateChirp(
        int sampleRate,
        int durationMs = DefaultDurationMs,
        double startFreqHz = DefaultStartFreqHz,
        double endFreqHz = DefaultEndFreqHz,
        float amplitude = 0.65f)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationMs);

        int frameCount = Math.Max(16, (sampleRate * durationMs) / 1000);
        float[] chirp = new float[frameCount];
        double durationSec = frameCount / (double)sampleRate;
        double ratio = endFreqHz / startFreqHz;
        double lnRatio = Math.Log(ratio);

        for (int i = 0; i < frameCount; i++)
        {
            double t = i / (double)sampleRate;
            double phase = 2.0 * Math.PI * startFreqHz * durationSec * (Math.Pow(ratio, t / durationSec) - 1.0) / lnRatio;
            double window = 0.5 * (1.0 - Math.Cos((2.0 * Math.PI * i) / (frameCount - 1)));
            chirp[i] = (float)(amplitude * window * Math.Sin(phase));
        }

        return chirp;
    }

    public static int? FindPeakLatencyMs(
        ReadOnlySpan<float> recordedMono,
        int sampleRate,
        ReadOnlySpan<float> referenceChirp,
        int minLatencyMs,
        int maxLatencyMs,
        out double confidence,
        double minConfidence = 0.20)
    {
        confidence = 0.0;
        if (sampleRate <= 0 || referenceChirp.IsEmpty || recordedMono.Length <= referenceChirp.Length)
        {
            return null;
        }

        double refEnergy = 0.0;
        for (int i = 0; i < referenceChirp.Length; i++)
        {
            double s = referenceChirp[i];
            refEnergy += s * s;
        }

        if (refEnergy <= 1e-9)
        {
            return null;
        }

        int minOffset = Math.Clamp((minLatencyMs * sampleRate) / 1000, 0, recordedMono.Length - referenceChirp.Length);
        int maxOffset = Math.Clamp((maxLatencyMs * sampleRate) / 1000, minOffset, recordedMono.Length - referenceChirp.Length);

        double bestCorr = -1.0;
        int bestOffset = -1;

        for (int offset = minOffset; offset <= maxOffset; offset++)
        {
            double dot = 0.0;
            double segEnergy = 0.0;
            for (int n = 0; n < referenceChirp.Length; n++)
            {
                double r = recordedMono[offset + n];
                double c = referenceChirp[n];
                dot += r * c;
                segEnergy += r * r;
            }

            if (segEnergy <= 1e-7)
            {
                continue;
            }

            double corr = dot / Math.Sqrt(segEnergy * refEnergy);
            if (corr > bestCorr)
            {
                bestCorr = corr;
                bestOffset = offset;
            }
        }

        if (bestOffset < 0 || bestCorr < minConfidence)
        {
            confidence = Math.Max(0.0, bestCorr);
            return null;
        }

        confidence = bestCorr;
        return (int)Math.Round((bestOffset * 1000.0) / sampleRate);
    }

    public static int ComputeMedian(IReadOnlyList<int> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0)
        {
            throw new ArgumentException("Cannot Compute Median Of An Empty Sequence.", nameof(values));
        }

        int[] sorted = [.. values];
        Array.Sort(sorted);
        int mid = sorted.Length / 2;
        return sorted.Length % 2 == 1
            ? sorted[mid]
            : (sorted[mid - 1] + sorted[mid]) / 2;
    }
}
