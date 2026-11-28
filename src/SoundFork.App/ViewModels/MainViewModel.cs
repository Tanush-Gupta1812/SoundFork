using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SoundFork.App.Services;
using SoundFork.Core;
using SoundFork.Core.Engine;

namespace SoundFork.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private static readonly Action<ILogger, Exception?> LogEngineRestartFailed =
        LoggerMessage.Define(LogLevel.Error, new EventId(1, nameof(RestartMirroringAsync)), "Failed to update mirroring engine state.");

    private readonly IAudioDeviceProvider _deviceProvider;
    private readonly IVirtualDeviceProvider _virtualDeviceProvider;
    private readonly MirroringEngine _engine;
    private readonly SettingsStore _settingsStore;
    private readonly RollingFileLoggerProvider _fileLogger;
    private readonly ILogger<MainViewModel> _logger;
    private readonly Action<Action> _dispatchToUi;
    private readonly SemaphoreSlim _engineOpLock = new(1, 1);

    private AppSettings _settings = new();
    private AudioDeviceInfo? _virtualEndpoint;
    private CancellationTokenSource? _meterLoopCts;
    private bool _suppressUpdates;
    private int _disposed;

    [ObservableProperty]
    public partial bool MasterEnabled { get; set; } = true;

    [ObservableProperty]
    public partial bool IsVirtualDeviceInstalled { get; set; }

    [ObservableProperty]
    public partial bool IsVirtualDeviceDefault { get; set; }

    [ObservableProperty]
    public partial bool ShowDefaultInstructions { get; set; }

    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    [ObservableProperty]
    public partial bool IsSyncDialogOpen { get; set; }

    [ObservableProperty]
    public partial bool IsTestClickPlaying { get; set; }

    [ObservableProperty]
    public partial int MasterVolumePercent { get; set; } = 80;

    [ObservableProperty]
    public partial bool StartWithWindows { get; set; }

    [ObservableProperty]
    public partial bool MinimizeToTray { get; set; } = true;

    [ObservableProperty]
    public partial bool RestoreLastDevices { get; set; } = true;

    [ObservableProperty]
    public partial BufferProfile SelectedBufferProfile { get; set; } = BufferProfile.Balanced;

    [ObservableProperty]
    public partial string SelectedTheme { get; set; } = "Dark";

    [ObservableProperty]
    public partial string? SelectedPresetName { get; set; }

    [ObservableProperty]
    public partial string ReconnectingBannerText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasReconnectingDevice { get; set; }

    public MainViewModel(
        IAudioDeviceProvider deviceProvider,
        IVirtualDeviceProvider virtualDeviceProvider,
        MirroringEngine engine,
        SettingsStore settingsStore,
        RollingFileLoggerProvider fileLogger,
        ILogger<MainViewModel> logger,
        Action<Action> dispatchToUi)
    {
        _deviceProvider = deviceProvider;
        _virtualDeviceProvider = virtualDeviceProvider;
        _engine = engine;
        _settingsStore = settingsStore;
        _fileLogger = fileLogger;
        _logger = logger;
        _dispatchToUi = dispatchToUi;

        _deviceProvider.DevicesChanged += OnDevicesChanged;
        _deviceProvider.DefaultRenderDeviceChanged += OnDefaultRenderDeviceChanged;
    }

    public ObservableCollection<OutputDeviceViewModel> Devices { get; } = [];

    public ObservableCollection<string> PresetNames { get; } = [];

    public string VirtualDeviceDisplayName => _virtualEndpoint?.FriendlyName ?? _virtualDeviceProvider.VirtualDeviceName;

    public int SelectedConnectedCount => Devices.Count(d => d.IsConnected && d.IsSelected);

    public bool ShowFewerThanTwoHint => IsVirtualDeviceInstalled && MasterEnabled && SelectedConnectedCount < 2;

    public string DeviceSummaryText => $"{SelectedConnectedCount} of {Devices.Count} selected";

    public string StatusHeadline
    {
        get
        {
            if (!IsVirtualDeviceInstalled)
            {
                return "Virtual speaker not installed";
            }

            if (!MasterEnabled)
            {
                return $"Paused · {SelectedConnectedCount} ready";
            }

            if (SelectedConnectedCount == 0)
            {
                return "Select output devices";
            }

            return SelectedConnectedCount == 1
                ? "Playing to 1 device"
                : $"Playing to {SelectedConnectedCount} devices";
        }
    }

    public string StatusPillText
    {
        get
        {
            if (!IsVirtualDeviceInstalled)
            {
                return "Setup needed";
            }

            if (!MasterEnabled)
            {
                return "Paused";
            }

            if (HasReconnectingDevice)
            {
                return "Reconnecting";
            }

            return SelectedConnectedCount switch
            {
                0 => "Standby",
                1 => "Single output",
                _ => "Active"
            };
        }
    }

    public string DefaultButtonLabel => IsVirtualDeviceDefault
        ? "Windows default active"
        : "Set as Windows default";

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        _suppressUpdates = true;
        try
        {
            _settings = await _settingsStore.LoadAsync(cancellationToken).ConfigureAwait(true);
            StartWithWindows = _settings.StartWithWindows;
            MinimizeToTray = _settings.MinimizeToTray;
            RestoreLastDevices = _settings.RestoreLastDevices;
            SelectedBufferProfile = _settings.BufferProfile;
            SelectedTheme = _settings.ThemeMode;

            PresetNames.Clear();
            foreach (AudioPreset preset in _settings.Presets)
            {
                PresetNames.Add(preset.Name);
            }

            SelectedPresetName = _settings.SelectedPresetName;
            RefreshDeviceListInternal();
        }
        finally
        {
            _suppressUpdates = false;
        }

        await RestartMirroringAsync(cancellationToken).ConfigureAwait(true);
        StartMeterLoop();
    }

    partial void OnMasterEnabledChanged(bool value)
    {
        NotifyStatusProperties();
        if (!_suppressUpdates)
        {
            _ = RestartMirroringAsync(CancellationToken.None);
        }
    }

    partial void OnStartWithWindowsChanged(bool value)
    {
        if (_suppressUpdates)
        {
            return;
        }

        _settings.StartWithWindows = value;
        StartupService.SetStartWithWindows(value);
        _ = _settingsStore.SaveAsync(_settings, CancellationToken.None);
    }

    partial void OnMinimizeToTrayChanged(bool value)
    {
        if (_suppressUpdates)
        {
            return;
        }

        _settings.MinimizeToTray = value;
        _ = _settingsStore.SaveAsync(_settings, CancellationToken.None);
    }

    partial void OnRestoreLastDevicesChanged(bool value)
    {
        if (_suppressUpdates)
        {
            return;
        }

        _settings.RestoreLastDevices = value;
        _ = _settingsStore.SaveAsync(_settings, CancellationToken.None);
    }

    partial void OnSelectedBufferProfileChanged(BufferProfile value)
    {
        if (_suppressUpdates)
        {
            return;
        }

        _settings.BufferProfile = value;
        _ = _settingsStore.SaveAsync(_settings, CancellationToken.None);
        _ = RestartMirroringAsync(CancellationToken.None);
    }

    partial void OnSelectedThemeChanged(string value)
    {
        if (_suppressUpdates)
        {
            return;
        }

        _settings.ThemeMode = value;
        _ = _settingsStore.SaveAsync(_settings, CancellationToken.None);
        ThemeChanged?.Invoke(value);
    }

    partial void OnSelectedPresetNameChanged(string? value)
    {
        if (_suppressUpdates || string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        AudioPreset? preset = _settings.Presets.FirstOrDefault(p => string.Equals(p.Name, value, StringComparison.Ordinal));
        if (preset is null)
        {
            return;
        }

        _suppressUpdates = true;
        try
        {
            ApplyDeviceStates(preset.Devices);
            _settings.SelectedPresetName = value;
        }
        finally
        {
            _suppressUpdates = false;
        }

        _ = _settingsStore.SaveAsync(_settings, CancellationToken.None);
        _ = RestartMirroringAsync(CancellationToken.None);
    }

    public event Action<string>? ThemeChanged;

    [RelayCommand]
    private void RefreshDevices()
    {
        _suppressUpdates = true;
        try
        {
            RefreshDeviceListInternal();
        }
        finally
        {
            _suppressUpdates = false;
        }

        _ = RestartMirroringAsync(CancellationToken.None);
    }

    [RelayCommand]
    private async Task OpenSoundSettingsAsync()
    {
        ShowDefaultInstructions = true;
        await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:sound"));
    }

    [RelayCommand]
    private void OpenSettings() => IsSettingsOpen = true;

    [RelayCommand]
    private void CloseSettings() => IsSettingsOpen = false;

    [RelayCommand]
    private void OpenSyncDialog() => IsSyncDialogOpen = true;

    [RelayCommand]
    private void CloseSyncDialog()
    {
        IsTestClickPlaying = false;
        _engine.SetCalibrationMode(false);
        IsSyncDialogOpen = false;
    }

    [RelayCommand]
    private void ToggleTestClick()
    {
        IsTestClickPlaying = !IsTestClickPlaying;
        _engine.SetCalibrationMode(IsTestClickPlaying);
    }

    [RelayCommand]
    private void ResetSyncDelays()
    {
        foreach (OutputDeviceViewModel dev in Devices)
        {
            dev.DelayMs = 0;
        }
    }

    [RelayCommand]
    private void AutoEstimateDelays()
    {
        Dictionary<string, int> latencies = new(StringComparer.OrdinalIgnoreCase);
        foreach (OutputDeviceViewModel dev in Devices)
        {
            if (dev.IsConnected && dev.IsSelected)
            {
                latencies[dev.EndpointId] = _deviceProvider.GetEstimatedLatencyMs(dev.EndpointId);
            }
        }

        if (latencies.Count < 2)
        {
            return;
        }

        Dictionary<string, int> delays = Core.Dsp.LatencyCompensationCalculator.ComputeDelays(latencies);
        foreach (OutputDeviceViewModel dev in Devices)
        {
            if (delays.TryGetValue(dev.EndpointId, out int delayMs))
            {
                dev.DelayMs = delayMs;
            }
        }
    }

    [RelayCommand]
    private async Task SaveSyncDelaysAsync()
    {
        PersistCurrentDeviceStates();
        await _settingsStore.SaveAsync(_settings, CancellationToken.None).ConfigureAwait(true);
        CloseSyncDialog();
    }

    public async Task SavePresetAsync(string presetName)
    {
        if (string.IsNullOrWhiteSpace(presetName))
        {
            return;
        }

        string trimmed = presetName.Trim();
        AudioPreset? existing = _settings.Presets.FirstOrDefault(p => string.Equals(p.Name, trimmed, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            existing = new AudioPreset { Name = trimmed };
            _settings.Presets.Add(existing);
            PresetNames.Add(trimmed);
        }

        existing.Devices = CaptureDeviceStates();
        _settings.SelectedPresetName = trimmed;
        SelectedPresetName = trimmed;
        await _settingsStore.SaveAsync(_settings, CancellationToken.None).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task InstallDriverAsync()
    {
        string infPath = Path.Combine(AppContext.BaseDirectory, "driver", "SoundForkSpeaker.inf");
        if (!File.Exists(infPath))
        {
            return;
        }

        if (await SoundFork.Devices.DriverInstaller.InstallDriverAsync(infPath, CancellationToken.None).ConfigureAwait(true))
        {
            RefreshDevices();
        }
    }

    [RelayCommand]
    private async Task UninstallDriverAsync()
    {
        if (await SoundFork.Devices.DriverInstaller.UninstallDriverAsync("SoundForkSpeaker.inf", CancellationToken.None).ConfigureAwait(true))
        {
            RefreshDevices();
        }
    }

    public Task ExportLogsAsync(string destinationPath, CancellationToken cancellationToken)
    {
        return _fileLogger.ExportLogsAsync(destinationPath, cancellationToken);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _deviceProvider.DevicesChanged -= OnDevicesChanged;
        _deviceProvider.DefaultRenderDeviceChanged -= OnDefaultRenderDeviceChanged;
        _meterLoopCts?.Cancel();
        _meterLoopCts?.Dispose();
        _engineOpLock.Dispose();
    }

    private void RefreshDeviceListInternal()
    {
        IReadOnlyList<AudioDeviceInfo> allRender = _deviceProvider.GetRenderDevices();
        AudioDeviceInfo? defaultRender = _deviceProvider.GetDefaultRenderDevice();

        _virtualEndpoint = _virtualDeviceProvider.FindVirtualEndpoint(allRender);
        IsVirtualDeviceInstalled = _virtualEndpoint is not null;
        IsVirtualDeviceDefault = _virtualEndpoint is not null &&
                                 defaultRender is not null &&
                                 string.Equals(_virtualEndpoint.EndpointId, defaultRender.EndpointId, StringComparison.OrdinalIgnoreCase);

        OnPropertyChanged(nameof(VirtualDeviceDisplayName));
        OnPropertyChanged(nameof(DefaultButtonLabel));

        List<AudioDeviceInfo> physicalDevices = allRender
            .Where(d => !_virtualDeviceProvider.IsVirtualEndpoint(d))
            .ToList();

        Devices.Clear();
        foreach (AudioDeviceInfo info in physicalDevices)
        {
            OutputDeviceViewModel vm = new(info, OnDeviceStateChanged);
            Devices.Add(vm);
        }

        if (_settings.RestoreLastDevices && _settings.LastDevices.Count > 0)
        {
            ApplyDeviceStates(_settings.LastDevices);
        }

        NotifyStatusProperties();
    }

    private void ApplyDeviceStates(List<SavedDeviceState> savedStates)
    {
        foreach (SavedDeviceState saved in savedStates)
        {
            OutputDeviceViewModel? match = Devices.FirstOrDefault(
                d => string.Equals(d.EndpointId, saved.EndpointId, StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                continue;
            }

            match.IsSelected = saved.IsSelected;
            match.VolumePercent = saved.VolumePercent;
            match.IsMuted = saved.IsMuted;
            match.DelayMs = saved.DelayMs;
        }
    }

    private List<SavedDeviceState> CaptureDeviceStates()
    {
        return Devices.Select(d => new SavedDeviceState
        {
            EndpointId = d.EndpointId,
            IsSelected = d.IsSelected,
            VolumePercent = d.VolumePercent,
            IsMuted = d.IsMuted,
            DelayMs = d.DelayMs
        }).ToList();
    }

    private void PersistCurrentDeviceStates()
    {
        _settings.LastDevices = CaptureDeviceStates();
    }

    private void OnDeviceStateChanged(bool requiresEngineRestart)
    {
        NotifyStatusProperties();
        if (_suppressUpdates)
        {
            return;
        }

        PersistCurrentDeviceStates();
        _ = _settingsStore.SaveAsync(_settings, CancellationToken.None);
        if (requiresEngineRestart)
        {
            _ = RestartMirroringAsync(CancellationToken.None);
        }
    }

    private async Task RestartMirroringAsync(CancellationToken cancellationToken)
    {
        await _engineOpLock.WaitAsync(cancellationToken).ConfigureAwait(true);
        try
        {
            if (!IsVirtualDeviceInstalled || _virtualEndpoint is null || !MasterEnabled)
            {
                await Task.Run(() => _engine.StopAsync(cancellationToken), cancellationToken).ConfigureAwait(true);
                return;
            }

            List<OutputBranchConfig> activeOutputs = Devices
                .Where(d => d.IsSelected && d.IsConnected)
                .Select(d => d.BranchConfig)
                .ToList();

            if (activeOutputs.Count == 0)
            {
                await Task.Run(() => _engine.StopAsync(cancellationToken), cancellationToken).ConfigureAwait(true);
                return;
            }

            string captureId = _virtualEndpoint.EndpointId;
            BufferProfile profile = SelectedBufferProfile;
            await Task.Run(() => _engine.StartAsync(captureId, activeOutputs, profile, cancellationToken), cancellationToken)
                .ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            LogEngineRestartFailed(_logger, ex);
        }
        finally
        {
            _engineOpLock.Release();
        }
    }

    private void StartMeterLoop()
    {
        _meterLoopCts = new CancellationTokenSource();
        CancellationToken token = _meterLoopCts.Token;
        _ = Task.Run(async () =>
        {
            using PeriodicTimer timer = new(TimeSpan.FromMilliseconds(100));
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                IReadOnlyList<OutputMeterSnapshot> snapshots = _engine.GetMeterSnapshots();
                _dispatchToUi(() =>
                {
                    bool anyReconnecting = false;
                    string reconnectingName = string.Empty;

                    foreach (OutputMeterSnapshot snap in snapshots)
                    {
                        OutputDeviceViewModel? vm = Devices.FirstOrDefault(
                            d => string.Equals(d.EndpointId, snap.EndpointId, StringComparison.OrdinalIgnoreCase));
                        if (vm is null)
                        {
                            continue;
                        }

                        vm.PeakLevelPercent = Math.Clamp(snap.PeakLevel * 100.0, 0.0, 100.0);
                        vm.IsReconnecting = snap.IsReconnecting;
                        if (snap.IsReconnecting)
                        {
                            anyReconnecting = true;
                            reconnectingName = vm.FriendlyName;
                        }
                    }

                    HasReconnectingDevice = anyReconnecting;
                    ReconnectingBannerText = anyReconnecting
                        ? $"{reconnectingName} disconnected during playback. Other devices will keep playing."
                        : string.Empty;
                    OnPropertyChanged(nameof(StatusPillText));
                });
            }
        }, CancellationToken.None);
    }

    private void NotifyStatusProperties()
    {
        OnPropertyChanged(nameof(SelectedConnectedCount));
        OnPropertyChanged(nameof(ShowFewerThanTwoHint));
        OnPropertyChanged(nameof(DeviceSummaryText));
        OnPropertyChanged(nameof(StatusHeadline));
        OnPropertyChanged(nameof(StatusPillText));
    }

    private void OnDevicesChanged()
    {
        _dispatchToUi(RefreshDevices);
    }

    private void OnDefaultRenderDeviceChanged(string endpointId)
    {
        _dispatchToUi(() =>
        {
            IsVirtualDeviceDefault = _virtualEndpoint is not null &&
                                     string.Equals(_virtualEndpoint.EndpointId, endpointId, StringComparison.OrdinalIgnoreCase);
            OnPropertyChanged(nameof(DefaultButtonLabel));
        });
    }
}
