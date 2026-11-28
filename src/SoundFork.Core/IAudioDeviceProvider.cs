namespace SoundFork.Core;

public interface IAudioDeviceProvider : IDisposable
{
    event Action? DevicesChanged;

    event Action<string>? DefaultRenderDeviceChanged;

    IReadOnlyList<AudioDeviceInfo> GetRenderDevices();

    AudioDeviceInfo? GetDefaultRenderDevice();

    IAudioCaptureSource CreateLoopbackCapture(string endpointId, BufferProfile profile);

    IAudioRenderTarget CreateRenderTarget(string endpointId, BufferProfile profile);

    int GetEstimatedLatencyMs(string endpointId);
}
