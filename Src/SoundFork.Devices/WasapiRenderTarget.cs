using System.Runtime.InteropServices;
using SoundFork.Core;
using SoundFork.Core.Dsp;
using SoundFork.Devices.Interop;

namespace SoundFork.Devices;

/// <summary>
/// Event-driven shared-mode WASAPI render target for a single physical output endpoint.
/// </summary>
public sealed class WasapiRenderTarget : IAudioRenderTarget
{
    private readonly IAudioClient _audioClient;
    private readonly IAudioRenderClient _renderClient;
    private readonly IAudioSessionControl? _sessionControl;
    private readonly SessionEventsCallback? _sessionCallback;
    private readonly AutoResetEvent _bufferEvent;

    private int _disposed;

    internal WasapiRenderTarget(string endpointId, IMMDevice device, BufferProfile profile)
    {
        EndpointId = endpointId;

        Guid iidClient = WasapiConstants.IidIAudioClient;
        Marshal.ThrowExceptionForHR(device.Activate(ref iidClient, 23 /* CLSCTX_ALL */, nint.Zero, out object clientObj));
        _audioClient = (IAudioClient)clientObj;

        Marshal.ThrowExceptionForHR(_audioClient.GetMixFormat(out nint mixFmtPtr));
        try
        {
            Format = WaveFormatParser.Parse(mixFmtPtr);
            long hnsDuration = WaveFormatParser.ProfileToHnsDuration(profile);

            Marshal.ThrowExceptionForHR(_audioClient.Initialize(
                AudioClientShareMode.Shared,
                AudioClientStreamFlags.EventCallback,
                hnsDuration,
                0,
                mixFmtPtr,
                nint.Zero));
        }
        finally
        {
            Marshal.FreeCoTaskMem(mixFmtPtr);
        }

        Marshal.ThrowExceptionForHR(_audioClient.GetBufferSize(out uint bufferFrames));
        BufferFrameCount = (int)bufferFrames;

        _bufferEvent = new AutoResetEvent(false);
        Marshal.ThrowExceptionForHR(_audioClient.SetEventHandle(_bufferEvent.SafeWaitHandle.DangerousGetHandle()));

        Guid iidRender = WasapiConstants.IidIAudioRenderClient;
        Marshal.ThrowExceptionForHR(_audioClient.GetService(ref iidRender, out object renderObj));
        _renderClient = (IAudioRenderClient)renderObj;

        Guid iidSession = WasapiConstants.IidIAudioSessionControl;
        if (_audioClient.GetService(ref iidSession, out object sessionObj) == 0)
        {
            _sessionControl = (IAudioSessionControl)sessionObj;
            _sessionCallback = new SessionEventsCallback(() => StreamInvalidated?.Invoke());
            _sessionControl.RegisterAudioSessionNotification(_sessionCallback);
        }
    }

    public string EndpointId { get; }

    public AudioFormat Format { get; }

    public WaitHandle BufferEvent => _bufferEvent;

    public int BufferFrameCount { get; }

    public event Action? StreamInvalidated;

    public void StartStream()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        Marshal.ThrowExceptionForHR(_audioClient.Start());
    }

    public void StopStream()
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        _audioClient.Stop();
    }

    public int GetCurrentPaddingFrames()
    {
        int hr = _audioClient.GetCurrentPadding(out uint padding);
        if (hr < 0)
        {
            StreamInvalidated?.Invoke();
            return BufferFrameCount;
        }

        return (int)padding;
    }

    public unsafe int WriteFrames(ReadOnlySpan<float> sourceInterleavedFloat)
    {
        int frameCount = sourceInterleavedFloat.Length / Format.Channels;
        if (frameCount <= 0)
        {
            return 0;
        }

        int hrGet = _renderClient.GetBuffer((uint)frameCount, out nint dataPtr);
        if (hrGet < 0)
        {
            StreamInvalidated?.Invoke();
            return 0;
        }

        int byteCount = frameCount * Format.BlockAlign;
        Span<byte> dstBytes = new((void*)dataPtr, byteCount);
        SampleFormatConverter.ConvertFloatToBytes(sourceInterleavedFloat, dstBytes, Format, frameCount);

        int hrRel = _renderClient.ReleaseBuffer((uint)frameCount, 0);
        if (hrRel < 0)
        {
            StreamInvalidated?.Invoke();
            return 0;
        }

        return frameCount;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (_sessionControl is not null && _sessionCallback is not null)
        {
            _sessionControl.UnregisterAudioSessionNotification(_sessionCallback);
        }

        _bufferEvent.Dispose();
    }

    private sealed class SessionEventsCallback(Action onInvalidated) : IAudioSessionEvents
    {
        public int OnDisplayNameChanged(string newDisplayName, ref Guid eventContext) => 0;
        public int OnIconPathChanged(string newIconPath, ref Guid eventContext) => 0;
        public int OnSimpleVolumeChanged(float newVolume, bool newMute, ref Guid eventContext) => 0;
        public int OnChannelVolumeChanged(uint channelCount, nint newChannelVolumeArray, uint changedChannel, ref Guid eventContext) => 0;
        public int OnGroupingParamChanged(ref Guid newGroupingParam, ref Guid eventContext) => 0;
        public int OnStateChanged(int newState) => 0;

        public int OnSessionDisconnected(int disconnectReason)
        {
            onInvalidated();
            return 0;
        }
    }
}
