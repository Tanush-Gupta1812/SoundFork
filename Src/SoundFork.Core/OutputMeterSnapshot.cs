namespace SoundFork.Core;

public readonly record struct OutputMeterSnapshot(
    string EndpointId,
    float PeakLevel,
    bool IsConnected,
    bool IsReconnecting,
    double BufferFillRatio,
    double DriftPpm);
