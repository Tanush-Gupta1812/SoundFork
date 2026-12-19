namespace SoundFork.Core;

public interface IAudioCaptureSource : IDisposable
{
    string EndpointId { get; }

    AudioFormat Format { get; }

    WaitHandle BufferEvent { get; }

    float EndpointVolume { get; }

    bool EndpointMuted { get; }

    event Action? EndpointVolumeChanged;

    event Action? StreamInvalidated;

    void StartStream();

    void StopStream();

    int ReadAvailableFrames(Span<float> destinationInterleavedFloat, out bool isSilent);
}
