using System.Runtime.InteropServices;
using SoundFork.Core;
using SoundFork.Core.Dsp;
using SoundFork.Devices.Interop;

namespace SoundFork.Devices;

/// <summary>
/// Event-driven shared-mode WASAPI loopback capture source with endpoint volume/mute tracking.
/// </summary>
public sealed class WasapiCaptureSource : IAudioCaptureSource
{
    private readonly IAudioClient _audioClient;
    private readonly IAudioCaptureClient _captureClient;
    private readonly IAudioEndpointVolume? _endpointVolume;
    private readonly IAudioSessionControl? _sessionControl;
    private readonly VolumeCallback? _volumeCallback;
    private readonly SessionEventsCallback? _sessionCallback;
    private readonly AutoResetEvent _bufferEvent;

    private float _cachedVolume = 1.0f;
    private int _cachedMuted;
    private int _disposed;

    internal WasapiCaptureSource(string endpointId, IMMDevice device, BufferProfile profile, bool isLoopback = true)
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
            AudioClientStreamFlags flags = isLoopback
                ? AudioClientStreamFlags.Loopback | AudioClientStreamFlags.EventCallback
                : AudioClientStreamFlags.EventCallback;

            Marshal.ThrowExceptionForHR(_audioClient.Initialize(
                AudioClientShareMode.Shared,
                flags,
                hnsDuration,
                0,
                mixFmtPtr,
                nint.Zero));
        }
        finally
        {
            Marshal.FreeCoTaskMem(mixFmtPtr);
        }

        _bufferEvent = new AutoResetEvent(false);
        Marshal.ThrowExceptionForHR(_audioClient.SetEventHandle(_bufferEvent.SafeWaitHandle.DangerousGetHandle()));

        Guid iidCapture = WasapiConstants.IidIAudioCaptureClient;
        Marshal.ThrowExceptionForHR(_audioClient.GetService(ref iidCapture, out object captureObj));
        _captureClient = (IAudioCaptureClient)captureObj;

        Guid iidVolume = WasapiConstants.IidIAudioEndpointVolume;
        if (device.Activate(ref iidVolume, 23, nint.Zero, out object volObj) == 0)
        {
            _endpointVolume = (IAudioEndpointVolume)volObj;
            if (_endpointVolume.GetMasterVolumeLevelScalar(out float vol) == 0)
            {
                Volatile.Write(ref _cachedVolume, Math.Clamp(vol, 0.0f, 1.0f));
            }

            if (_endpointVolume.GetMute(out bool muted) == 0)
            {
                Volatile.Write(ref _cachedMuted, muted ? 1 : 0);
            }

            _volumeCallback = new VolumeCallback(this);
            _endpointVolume.RegisterControlChangeNotify(_volumeCallback);
        }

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

    public float EndpointVolume => Volatile.Read(ref _cachedVolume);

    public bool EndpointMuted => Volatile.Read(ref _cachedMuted) != 0;

    public event Action? EndpointVolumeChanged;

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

    public unsafe int ReadAvailableFrames(Span<float> destinationInterleavedFloat, out bool isSilent)
    {
        isSilent = true;
        int totalFramesRead = 0;
        int maxFrames = destinationInterleavedFloat.Length / Format.Channels;

        while (totalFramesRead < maxFrames)
        {
            int hrNext = _captureClient.GetNextPacketSize(out uint packetFrames);
            if (hrNext < 0)
            {
                StreamInvalidated?.Invoke();
                break;
            }

            if (packetFrames == 0)
            {
                break;
            }

            int hrBuf = _captureClient.GetBuffer(
                out nint dataPtr,
                out uint numFramesToRead,
                out AudioClientBufferFlags flags,
                out _,
                out _);

            if (hrBuf < 0)
            {
                StreamInvalidated?.Invoke();
                break;
            }

            try
            {
                int framesToCopy = (int)Math.Min(numFramesToRead, (uint)(maxFrames - totalFramesRead));
                if (framesToCopy > 0)
                {
                    Span<float> dstSlice = destinationInterleavedFloat.Slice(
                        totalFramesRead * Format.Channels,
                        framesToCopy * Format.Channels);

                    if ((flags & AudioClientBufferFlags.Silent) != 0 || dataPtr == nint.Zero)
                    {
                        dstSlice.Clear();
                    }
                    else
                    {
                        isSilent = false;
                        int byteCount = framesToCopy * Format.BlockAlign;
                        ReadOnlySpan<byte> srcBytes = new((void*)dataPtr, byteCount);
                        SampleFormatConverter.ConvertBytesToFloat(srcBytes, Format, dstSlice, framesToCopy);
                    }

                    totalFramesRead += framesToCopy;
                }
            }
            finally
            {
                _captureClient.ReleaseBuffer(numFramesToRead);
            }
        }

        return totalFramesRead;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (_endpointVolume is not null && _volumeCallback is not null)
        {
            _endpointVolume.UnregisterControlChangeNotify(_volumeCallback);
        }

        if (_sessionControl is not null && _sessionCallback is not null)
        {
            _sessionControl.UnregisterAudioSessionNotification(_sessionCallback);
        }

        _bufferEvent.Dispose();
    }

    private void RefreshVolumeFromCom()
    {
        if (_endpointVolume is null)
        {
            return;
        }

        if (_endpointVolume.GetMasterVolumeLevelScalar(out float vol) == 0)
        {
            Volatile.Write(ref _cachedVolume, Math.Clamp(vol, 0.0f, 1.0f));
        }

        if (_endpointVolume.GetMute(out bool muted) == 0)
        {
            Volatile.Write(ref _cachedMuted, muted ? 1 : 0);
        }

        EndpointVolumeChanged?.Invoke();
    }

    private sealed class VolumeCallback(WasapiCaptureSource owner) : IAudioEndpointVolumeCallback
    {
        public int OnNotify(nint pNotify)
        {
            owner.RefreshVolumeFromCom();
            return 0;
        }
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
