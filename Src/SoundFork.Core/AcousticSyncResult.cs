namespace SoundFork.Core;

public sealed record AcousticSyncResult(
    IReadOnlyDictionary<string, int> DelaysMs,
    IReadOnlyDictionary<string, int> MeasuredLatenciesMs,
    string MicrophoneName);
