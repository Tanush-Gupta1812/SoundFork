using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using SoundFork.Core;
using SoundFork.Devices.Interop;

namespace SoundFork.Devices;

/// <summary>
/// WASAPI-backed <see cref="IAudioDeviceProvider"/> that enumerates render endpoints,
/// detects Bluetooth hands-free warnings, and tracks hot-plug/default changes.
/// </summary>
public sealed class WasapiDeviceProvider : IAudioDeviceProvider
{
    private static readonly Action<ILogger, uint, Exception?> LogSkippedEndpoint =
        LoggerMessage.Define<uint>(
            LogLevel.Debug,
            new EventId(1, nameof(GetRenderDevices)),
            "Skipped Unreadable Audio Endpoint At Index {Index}.");

    private readonly IMMDeviceEnumerator _enumerator;
    private readonly NotificationClient _notificationClient;
    private readonly ILogger<WasapiDeviceProvider> _logger;
    private int _disposed;

    public WasapiDeviceProvider(ILogger<WasapiDeviceProvider> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
        _notificationClient = new NotificationClient(this);
        Marshal.ThrowExceptionForHR(_enumerator.RegisterEndpointNotificationCallback(_notificationClient));
    }

    public event Action? DevicesChanged;

    public event Action<string>? DefaultRenderDeviceChanged;

    public IReadOnlyList<AudioDeviceInfo> GetRenderDevices()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

        Marshal.ThrowExceptionForHR(_enumerator.EnumAudioEndpoints(
            EDataFlow.Render,
            WasapiConstants.DeviceStateActive,
            out IMMDeviceCollection collection));

        Marshal.ThrowExceptionForHR(collection.GetCount(out uint count));
        List<AudioDeviceInfo> devices = new((int)count);

        for (uint i = 0; i < count; i++)
        {
            if (collection.Item(i, out IMMDevice device) != 0)
            {
                continue;
            }

            try
            {
                AudioDeviceInfo? info = TryReadDeviceInfo(device);
                if (info is not null)
                {
                    devices.Add(info);
                }
            }
            catch (Exception ex)
            {
                LogSkippedEndpoint(_logger, i, ex);
            }
        }

        return devices;
    }

    public AudioDeviceInfo? GetDefaultRenderDevice()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

        int hr = _enumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out IMMDevice device);
        if (hr != 0)
        {
            return null;
        }

        return TryReadDeviceInfo(device);
    }

    public IAudioCaptureSource CreateLoopbackCapture(string endpointId, BufferProfile profile)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        Marshal.ThrowExceptionForHR(_enumerator.GetDevice(endpointId, out IMMDevice device));
        return new WasapiCaptureSource(endpointId, device, profile);
    }

    public IAudioRenderTarget CreateRenderTarget(string endpointId, BufferProfile profile)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        Marshal.ThrowExceptionForHR(_enumerator.GetDevice(endpointId, out IMMDevice device));
        return new WasapiRenderTarget(endpointId, device, profile);
    }

    public int GetEstimatedLatencyMs(string endpointId)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_enumerator.GetDevice(endpointId, out IMMDevice device) != 0)
        {
            return 0;
        }

        Guid iidClient = WasapiConstants.IidIAudioClient;
        if (device.Activate(ref iidClient, 23, nint.Zero, out object clientObj) != 0)
        {
            return 0;
        }

        IAudioClient client = (IAudioClient)clientObj;
        long defaultPeriodHns = 0;
        _ = client.GetDevicePeriod(out defaultPeriodHns, out _);

        if (client.GetMixFormat(out nint fmtPtr) != 0 || fmtPtr == nint.Zero)
        {
            return (int)Math.Clamp(defaultPeriodHns / 10_000L, 0, 500);
        }

        try
        {
            if (client.Initialize(AudioClientShareMode.Shared, AudioClientStreamFlags.None, 0, 0, fmtPtr, nint.Zero) != 0)
            {
                return (int)Math.Clamp(defaultPeriodHns / 10_000L, 0, 500);
            }

            if (client.GetStreamLatency(out long hnsLatency) != 0 || hnsLatency <= 0)
            {
                return (int)Math.Clamp(defaultPeriodHns / 10_000L, 0, 500);
            }

            long effectiveHns = Math.Max(hnsLatency, defaultPeriodHns);
            return (int)Math.Clamp(effectiveHns / 10_000L, 0, 500);
        }
        finally
        {
            Marshal.FreeCoTaskMem(fmtPtr);
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _enumerator.UnregisterEndpointNotificationCallback(_notificationClient);
    }

    internal (string EndpointId, string FriendlyName, IMMDevice Device)? FindCalibrationMicrophone()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

        if (_enumerator.GetDefaultAudioEndpoint(EDataFlow.Capture, ERole.Multimedia, out IMMDevice defaultMic) == 0)
        {
            AudioDeviceInfo? info = TryReadDeviceInfo(defaultMic);
            if (info is not null && IsEligibleCalibrationMicrophone(info))
            {
                return (info.EndpointId, info.FriendlyName, defaultMic);
            }
        }

        if (_enumerator.EnumAudioEndpoints(EDataFlow.Capture, WasapiConstants.DeviceStateActive, out IMMDeviceCollection collection) != 0 ||
            collection.GetCount(out uint count) != 0)
        {
            return null;
        }

        (string EndpointId, string FriendlyName, IMMDevice Device)? fallback = null;
        for (uint i = 0; i < count; i++)
        {
            if (collection.Item(i, out IMMDevice dev) != 0)
            {
                continue;
            }

            AudioDeviceInfo? info = TryReadDeviceInfo(dev);
            if (info is null || !IsEligibleCalibrationMicrophone(info))
            {
                continue;
            }

            if (info.Transport == DeviceTransportKind.BuiltIn &&
                !info.FriendlyName.Contains("DroidCam", StringComparison.OrdinalIgnoreCase))
            {
                return (info.EndpointId, info.FriendlyName, dev);
            }

            fallback ??= (info.EndpointId, info.FriendlyName, dev);
        }

        return fallback;
    }

    internal string GetFriendlyNameOrId(string endpointId)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_enumerator.GetDevice(endpointId, out IMMDevice device) == 0)
        {
            return TryReadDeviceInfo(device)?.FriendlyName ?? endpointId;
        }

        return endpointId;
    }

    private static bool IsEligibleCalibrationMicrophone(AudioDeviceInfo info)
    {
        if (info.Transport is DeviceTransportKind.Bluetooth or DeviceTransportKind.Virtual)
        {
            return false;
        }

        string name = info.FriendlyName;
        return !name.Contains("CABLE Output", StringComparison.OrdinalIgnoreCase) &&
               !name.Contains("VB-Audio", StringComparison.OrdinalIgnoreCase) &&
               !name.Contains("Hands-Free", StringComparison.OrdinalIgnoreCase) &&
               !name.Contains("Stereo Mix", StringComparison.OrdinalIgnoreCase) &&
               !name.Contains("tranScreen", StringComparison.OrdinalIgnoreCase);
    }

    private static AudioDeviceInfo? TryReadDeviceInfo(IMMDevice device)
    {
        if (device.GetId(out string id) != 0 || string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        string friendlyName = id;
        string? enumeratorName = null;
        uint formFactor = (uint)EndpointFormFactor.UnknownFormFactor;

        if (device.OpenPropertyStore(WasapiConstants.StgmRead, out IPropertyStore props) == 0)
        {
            friendlyName = ReadStringProperty(props, WasapiConstants.PkeyDeviceFriendlyName) ?? id;
            enumeratorName = ReadStringProperty(props, WasapiConstants.PkeyDeviceEnumeratorName);
            formFactor = ReadUIntProperty(props, WasapiConstants.PkeyAudioEndpointFormFactor)
                ?? (uint)EndpointFormFactor.UnknownFormFactor;
        }

        AudioFormat? mixFormat = null;
        Guid iidClient = WasapiConstants.IidIAudioClient;
        if (device.Activate(ref iidClient, 23, nint.Zero, out object clientObj) == 0)
        {
            IAudioClient client = (IAudioClient)clientObj;
            if (client.GetMixFormat(out nint fmtPtr) == 0 && fmtPtr != nint.Zero)
            {
                try
                {
                    mixFormat = WaveFormatParser.Parse(fmtPtr);
                }
                finally
                {
                    Marshal.FreeCoTaskMem(fmtPtr);
                }
            }
        }

        DeviceTransportKind transport = WasapiDeviceClassifier.ClassifyTransport(formFactor, enumeratorName, friendlyName);
        bool isHfp = WasapiDeviceClassifier.IsHandsFreeProfile(transport, formFactor, mixFormat, friendlyName);

        return new AudioDeviceInfo(id, friendlyName, transport, IsConnected: true, isHfp, mixFormat);
    }

    private static string? ReadStringProperty(IPropertyStore props, PropertyKey key)
    {
        if (props.GetValue(ref key, out PropVariant pv) != 0)
        {
            return null;
        }

        try
        {
            return pv.vt == WasapiConstants.VtLpWstr && pv.data1 != nint.Zero
                ? Marshal.PtrToStringUni(pv.data1)
                : null;
        }
        finally
        {
            _ = WasapiConstants.PropVariantClear(ref pv);
        }
    }

    private static uint? ReadUIntProperty(IPropertyStore props, PropertyKey key)
    {
        if (props.GetValue(ref key, out PropVariant pv) != 0)
        {
            return null;
        }

        try
        {
            return pv.vt == WasapiConstants.VtUi4 ? (uint)pv.data1.ToInt64() : null;
        }
        finally
        {
            _ = WasapiConstants.PropVariantClear(ref pv);
        }
    }

    private sealed class NotificationClient(WasapiDeviceProvider owner) : IMMNotificationClient
    {
        public void OnDeviceStateChanged(string pwstrDeviceId, uint dwNewState) => owner.DevicesChanged?.Invoke();
        public void OnDeviceAdded(string pwstrDeviceId) => owner.DevicesChanged?.Invoke();
        public void OnDeviceRemoved(string pwstrDeviceId) => owner.DevicesChanged?.Invoke();
        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }

        public void OnDefaultDeviceChanged(EDataFlow flow, ERole role, string? pwstrDefaultDeviceId)
        {
            if (flow == EDataFlow.Render && role == ERole.Multimedia && !string.IsNullOrWhiteSpace(pwstrDefaultDeviceId))
            {
                owner.DefaultRenderDeviceChanged?.Invoke(pwstrDefaultDeviceId);
            }
        }
    }
}
