namespace SoundFork.Core;

public interface IAudioRenderTarget : IDisposable
{
    string EndpointId { get; }

    AudioFormat Format { get; }

    WaitHandle BufferEvent { get; }

    int BufferFrameCount { get; }

    event Action? StreamInvalidated;

    void StartStream();

    void StopStream();

    int GetCurrentPaddingFrames();

    int WriteFrames(ReadOnlySpan<float> sourceInterleavedFloat);
}
