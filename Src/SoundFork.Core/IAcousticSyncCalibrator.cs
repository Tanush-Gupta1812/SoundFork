namespace SoundFork.Core;

public interface IAcousticSyncCalibrator
{
    Task<AcousticSyncResult> MeasureDeviceDelaysAsync(
        IReadOnlyList<string> endpointIds,
        BufferProfile profile,
        CancellationToken cancellationToken);
}
