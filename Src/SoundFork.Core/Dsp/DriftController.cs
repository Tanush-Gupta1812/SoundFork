namespace SoundFork.Core.Dsp;

/// <summary>
/// PI drift controller that tracks ring-buffer fill level and outputs a smooth
/// fractional resampling rate adjustment to keep independent audio clocks synchronized.
/// </summary>
public sealed class DriftController
{
    private const double MaxRateAdjustment = 0.006; // +/- 6000 ppm
    private const double Kp = 0.012;
    private const double Ki = 0.00003;
    private const double ErrorFilterAlpha = 0.25;

    private double _filteredError;
    private double _integral;
    private double _lastAdjustment;

    public double CurrentDriftPpm => _lastAdjustment * 1_000_000.0;

    public void Reset()
    {
        _filteredError = 0.0;
        _integral = 0.0;
        _lastAdjustment = 0.0;
    }

    public double Update(int currentFillFrames, int targetFillFrames)
    {
        if (targetFillFrames <= 0)
        {
            return 1.0;
        }

        double rawError = (currentFillFrames - targetFillFrames) / (double)targetFillFrames;
        _filteredError += ErrorFilterAlpha * (rawError - _filteredError);

        _integral = Math.Clamp(_integral + _filteredError, -120.0, 120.0);
        double adjustment = (Kp * _filteredError) + (Ki * _integral);
        adjustment = Math.Clamp(adjustment, -MaxRateAdjustment, MaxRateAdjustment);

        _lastAdjustment = adjustment;
        return 1.0 + adjustment;
    }
}
