namespace SoundFork.Core;

public sealed record AudioDeviceInfo(
    string EndpointId,
    string FriendlyName,
    DeviceTransportKind Transport,
    bool IsConnected,
    bool IsHandsFreeWarning,
    AudioFormat? MixFormat);
