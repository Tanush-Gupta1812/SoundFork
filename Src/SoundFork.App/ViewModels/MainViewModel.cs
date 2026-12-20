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
        LoggerMessage.Define(LogLevel.Error, new EventId(1, nameof(RestartMirroringAsync)), "Failed To Update Mirroring Engine State.");
    private static readonly Action<ILogger, Exception?> LogAcousticSyncFailed =
        LoggerMessage.Define(LogLevel.Warning, new EventId(2, nameof(MeasureAcousticSyncAsync)), "Acoustic Mic Calibration Failed.");

    private readonly IAudioDeviceProvider _deviceProvider;
    private readonly IVirtualDeviceProvider _virtualDeviceProvider;
    private readonly IAcousticSyncCalibrator _acousticCalibrator;
    private readonly MirroringEngine _engine;
    private readonly SettingsStore _settingsStore;
    private readonly RollingFileLoggerProvider _fileLogger;
    private readonly ILogger<MainViewModel> _logger;
    private readonly Action<Action> _dispatchToUi;
    private readonly SemaphoreSlim _engineOpLock = new(1, 1);
    private readonly Dictionary<string, int> _syncDelaySnapshot = new(StringComparer.OrdinalIgnoreCase);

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
    public partial bool StartWithWindows { get; set; }

    [ObservableProperty]
    public partial bool MinimizeToTray { get; set; } = true;

    [ObservableProperty]
    public partial bool RestoreLastDevices { get; set; } = true;

    [ObservableProperty]
    public partial bool AutoEstimateOnDeviceSelect { get; set; } = true;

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

    [ObservableProperty]
    public partial string SyncStatusMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsMeasuringAcousticSync { get; set; }

    [ObservableProperty]
    public partial string DriverStatusMessage { get; set; } = string.Empty;

    public MainViewModel(
        IAudioDeviceProvider deviceProvider,
        IVirtualDeviceProvider virtualDeviceProvider,
        IAcousticSyncCalibrator acousticCalibrator,
        MirroringEngine engine,
        SettingsStore settingsStore,
        RollingFileLoggerProvider fileLogger,
        ILogger<MainViewModel> logger,
        Action<Action> dispatchToUi)
    {
        _deviceProvider = deviceProvider;
        _virtualDeviceProvider = virtualDeviceProvider;
        _acousticCalibrator = acousticCalibrator;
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

    public bool HasDevices => Devices.Count > 0;

    public bool HasNoDevices => Devices.Count == 0;

    public bool HasSelectedPreset => !string.IsNullOrWhiteSpace(SelectedPresetName);

    public bool ShowFewerThanTwoHint => IsVirtualDeviceInstalled && MasterEnabled && SelectedConnectedCount < 2;

    public string DeviceSummaryText => $"{SelectedConnectedCount} Of {Devices.Count} Selected";

    public string StatusHeadline
    {
        get
        {
            if (!IsVirtualDeviceInstalled)
            {
                return "Virtual Speaker Not Installed";
            }

            if (!MasterEnabled)
            {
                return $"Paused · {SelectedConnectedCount} Ready";
            }

            if (SelectedConnectedCount == 0)
            {
                return "Select Output Devices";
            }

            return SelectedConnectedCount == 1
                ? "Playing To 1 Device"
                : $"Playing To {SelectedConnectedCount} Devices";
        }
    }

    public string StatusPillText
    {
        get
        {
            if (!IsVirtualDeviceInstalled)
            {
                return "Setup Needed";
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
                1 => "Single Output",
                _ => "Active"
            };
        }
    }

    public string DefaultButtonLabel => IsVirtualDeviceDefault
        ? "Windows Default Active"
        : "Set As Windows Default";

    public string TestClickButtonLabel => IsTestClickPlaying
        ? "Pause Test Click"
        : "Play Test Click";

    public bool IsNotMeasuringAcousticSync => !IsMeasuringAcousticSync;

    public string MeasureMicButtonLabel => IsMeasuringAcousticSync
        ? "Measuring..."
        : "Measure With Mic";

    public bool IsDriverPackageBundled =>
        _virtualDeviceProvider.SupportsDriverInstall &&
        File.Exists(Path.Combine(AppContext.BaseDirectory, "driver", "SoundForkSpeaker.inf"));

    public bool HasSyncStatusMessage => !string.IsNullOrWhiteSpace(SyncStatusMessage);

    public bool HasDriverStatusMessage => !string.IsNullOrWhiteSpace(DriverStatusMessage);

    public bool IsLowLatencyProfile => SelectedBufferProfile == BufferProfile.LowLatency;

    public bool IsBalancedProfile => SelectedBufferProfile == BufferProfile.Balanced;

    public bool IsStableProfile => SelectedBufferProfile == BufferProfile.Stable;

    public string VirtualDeviceSetupMessage => _virtualDeviceProvider.SupportsDriverInstall
        ? $"No Virtual Speaker Was Detected ({_virtualDeviceProvider.VirtualDeviceName} Or VB-CABLE). Install A Virtual Speaker Driver, Then Click Refresh Devices."
        : $"No Virtual Speaker Was Detected. Install {_virtualDeviceProvider.VirtualDeviceName}, Then Click Refresh Devices.";

    public string VirtualDeviceDefaultInstructions =>
        $"In Windows Sound Settings, Choose '{VirtualDeviceDisplayName}' Under Output So System Audio Routes Through SoundFork.";

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        _suppressUpdates = true;
        try
        {
            _settings = await _settingsStore.LoadAsync(cancellationToken).ConfigureAwait(true);
            StartWithWindows = _settings.StartWithWindows;
            MinimizeToTray = _settings.MinimizeToTray;
            RestoreLastDevices = _settings.RestoreLastDevices;
            AutoEstimateOnDeviceSelect = _settings.AutoEstimateOnDeviceSelect;
            SelectedBufferProfile = _settings.BufferProfile;
            SelectedTheme = _settings.ThemeMode;

            PresetNames.Clear();
            foreach (AudioPreset preset in _settings.Presets)
            {
                PresetNames.Add(preset.Name);
            }

            SelectedPresetName = _settings.SelectedPresetName;
            RefreshDeviceListInternal(_settings.RestoreLastDevices ? _settings.LastDevices : null);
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

    partial void OnAutoEstimateOnDeviceSelectChanged(bool value)
    {
        if (_suppressUpdates)
        {
            return;
        }

        _settings.AutoEstimateOnDeviceSelect = value;
        _ = _settingsStore.SaveAsync(_settings, CancellationToken.None);
    }

    partial void OnSelectedBufferProfileChanged(BufferProfile value)
    {
        OnPropertyChanged(nameof(IsLowLatencyProfile));
        OnPropertyChanged(nameof(IsBalancedProfile));
        OnPropertyChanged(nameof(IsStableProfile));

        if (_suppressUpdates)
        {
            return;
        }

        _settings.BufferProfile = value;
        _ = _settingsStore.SaveAsync(_settings, CancellationToken.None);
        _ = RestartMirroringAsync(CancellationToken.None);
    }

    partial void OnIsTestClickPlayingChanged(bool value)
    {
        OnPropertyChanged(nameof(TestClickButtonLabel));
    }

    partial void OnSyncStatusMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasSyncStatusMessage));
    }

    partial void OnIsMeasuringAcousticSyncChanged(bool value)
    {
        OnPropertyChanged(nameof(IsNotMeasuringAcousticSync));
        OnPropertyChanged(nameof(MeasureMicButtonLabel));
    }

    partial void OnDriverStatusMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasDriverStatusMessage));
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
        OnPropertyChanged(nameof(HasSelectedPreset));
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
            List<SavedDeviceState> sessionStates = CaptureDeviceStates();
            if (sessionStates.Count > 0)
            {
                PersistCurrentDeviceStates();
            }

            List<SavedDeviceState>? statesToApply = _settings.RestoreLastDevices
                ? _settings.LastDevices
                : sessionStates;
            RefreshDeviceListInternal(statesToApply);

            if (AutoEstimateOnDeviceSelect)
            {
                List<int> selectedDelays = Devices
                    .Where(d => d.IsConnected && d.IsSelected)
                    .Select(d => d.DelayMs)
                    .ToList();
                if (Core.Dsp.LatencyCompensationCalculator.ShouldAutoEstimateOnSelection(selectedDelays))
                {
                    TryApplyAutoEstimatedDelays(updateSyncSnapshot: false);
                }
            }

            PersistCurrentDeviceStates();
        }
        finally
        {
            _suppressUpdates = false;
        }

        _ = _settingsStore.SaveAsync(_settings, CancellationToken.None);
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
    private void OpenSyncDialog()
    {
        _syncDelaySnapshot.Clear();
        foreach (OutputDeviceViewModel dev in Devices)
        {
            _syncDelaySnapshot[dev.EndpointId] = dev.DelayMs;
        }

        SyncStatusMessage = _engine.IsRunning
            ? "Adjust Delays Until You Hear One Clean Click Across All Speakers."
            : "Mirroring Is Not Active Yet. Enable A Virtual Speaker And Select At Least One Output To Hear The Test Click.";
        IsSyncDialogOpen = true;
    }

    [RelayCommand]
    private void CloseSyncDialog()
    {
        IsTestClickPlaying = false;
        _engine.SetCalibrationMode(false);

        if (_syncDelaySnapshot.Count > 0)
        {
            _suppressUpdates = true;
            try
            {
                foreach (OutputDeviceViewModel dev in Devices)
                {
                    if (_syncDelaySnapshot.TryGetValue(dev.EndpointId, out int originalDelay))
                    {
                        dev.DelayMs = originalDelay;
                    }
                }

                PersistCurrentDeviceStates();
            }
            finally
            {
                _suppressUpdates = false;
                _syncDelaySnapshot.Clear();
            }

            _ = _settingsStore.SaveAsync(_settings, CancellationToken.None);
        }

        SyncStatusMessage = string.Empty;
        IsSyncDialogOpen = false;
    }

    [RelayCommand]
    private void ToggleTestClick()
    {
        if (!_engine.IsRunning)
        {
            IsTestClickPlaying = false;
            _engine.SetCalibrationMode(false);
            SyncStatusMessage = "Cannot Play Test Click While Mirroring Is Stopped. Install/Enable A Virtual Speaker And Select An Output Device First.";
            return;
        }

        IsTestClickPlaying = !IsTestClickPlaying;
        _engine.SetCalibrationMode(IsTestClickPlaying);
        SyncStatusMessage = IsTestClickPlaying
            ? "Playing 1 kHz Test Click Every 750 ms Across Active Outputs."
            : "Test Click Paused.";
    }

    [RelayCommand]
    private void ResetSyncDelays()
    {
        _suppressUpdates = true;
        try
        {
            foreach (OutputDeviceViewModel dev in Devices)
            {
                dev.DelayMs = 0;
            }
        }
        finally
        {
            _suppressUpdates = false;
        }

        SyncStatusMessage = "Delays Reset To 0 ms. Click Save To Apply Or Cancel To Revert.";
    }

    [RelayCommand]
    private async Task AutoEstimateDelaysAsync()
    {
        if (!TryApplyAutoEstimatedDelays(updateSyncSnapshot: true))
        {
            SyncStatusMessage = "Select And Connect At Least 2 Output Devices To Auto-Estimate Sync Delays.";
            return;
        }

        PersistCurrentDeviceStates();
        await _settingsStore.SaveAsync(_settings, CancellationToken.None).ConfigureAwait(true);

        bool anyNonZero = Devices.Any(d => d.IsConnected && d.IsSelected && d.DelayMs > 0);
        SyncStatusMessage = anyNonZero
            ? "Estimated Delays Applied & Saved (WASAPI + Transport Baseline). Fine-Tune With The Test Click If Needed."
            : "Selected Devices Share The Same Transport Baseline (0 ms Offset). Click 'Measure With Mic' To Detect Real Acoustic Speaker Delay, Or Adjust +/- Manually.";
    }

    [RelayCommand]
    private async Task MeasureAcousticSyncAsync()
    {
        if (IsMeasuringAcousticSync)
        {
            return;
        }

        List<OutputDeviceViewModel> targets = Devices
            .Where(d => d.IsConnected && d.IsSelected)
            .ToList();

        if (targets.Count < 2)
        {
            SyncStatusMessage = "Select And Connect At Least 2 Output Devices To Measure Acoustic Sync.";
            return;
        }

        IsMeasuringAcousticSync = true;
        IsTestClickPlaying = false;
        _engine.SetCalibrationMode(false);
        SyncStatusMessage = "Measuring Speaker Latency With Your Microphone (You Will Hear 3 Short Chirps Per Speaker)...";

        try
        {
            List<string> targetIds = targets.Select(t => t.EndpointId).ToList();
            BufferProfile profile = SelectedBufferProfile;

            await _engineOpLock.WaitAsync(CancellationToken.None).ConfigureAwait(true);
            AcousticSyncResult result;
            try
            {
                await Task.Run(() => _engine.StopAsync(CancellationToken.None), CancellationToken.None).ConfigureAwait(true);
                result = await _acousticCalibrator
                    .MeasureDeviceDelaysAsync(targetIds, profile, CancellationToken.None)
                    .ConfigureAwait(true);
            }
            finally
            {
                _engineOpLock.Release();
            }

            _suppressUpdates = true;
            try
            {
                foreach (OutputDeviceViewModel dev in Devices)
                {
                    if (result.DelaysMs.TryGetValue(dev.EndpointId, out int delayMs))
                    {
                        dev.DelayMs = delayMs;
                        _syncDelaySnapshot[dev.EndpointId] = delayMs;
                    }
                }
            }
            finally
            {
                _suppressUpdates = false;
            }

            PersistCurrentDeviceStates();
            await _settingsStore.SaveAsync(_settings, CancellationToken.None).ConfigureAwait(true);

            string summary = string.Join(", ", targets.Select(t =>
            {
                int measured = result.MeasuredLatenciesMs.GetValueOrDefault(t.EndpointId);
                int applied = result.DelaysMs.GetValueOrDefault(t.EndpointId);
                return $"{t.FriendlyName}: {measured} ms (+{applied} ms Delay)";
            }));

            SyncStatusMessage = $"Measured Via {result.MicrophoneName} & Saved: {summary}.";
        }
        catch (Exception ex)
        {
            LogAcousticSyncFailed(_logger, ex);
            SyncStatusMessage = ex.Message;
        }
        finally
        {
            IsMeasuringAcousticSync = false;
            await RestartMirroringAsync(CancellationToken.None).ConfigureAwait(true);
        }
    }

    [RelayCommand]
    private async Task SaveSyncDelaysAsync()
    {
        IsTestClickPlaying = false;
        _engine.SetCalibrationMode(false);
        _syncDelaySnapshot.Clear();
        PersistCurrentDeviceStates();
        await _settingsStore.SaveAsync(_settings, CancellationToken.None).ConfigureAwait(true);
        SyncStatusMessage = string.Empty;
        IsSyncDialogOpen = false;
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
    private async Task DeleteSelectedPresetAsync()
    {
        if (string.IsNullOrWhiteSpace(SelectedPresetName))
        {
            return;
        }

        string nameToRemove = SelectedPresetName;
        _settings.Presets.RemoveAll(p => string.Equals(p.Name, nameToRemove, StringComparison.OrdinalIgnoreCase));
        string? listItem = PresetNames.FirstOrDefault(n => string.Equals(n, nameToRemove, StringComparison.OrdinalIgnoreCase));
        if (listItem is not null)
        {
            PresetNames.Remove(listItem);
        }

        _suppressUpdates = true;
        try
        {
            _settings.SelectedPresetName = null;
            SelectedPresetName = null;
        }
        finally
        {
            _suppressUpdates = false;
        }

        await _settingsStore.SaveAsync(_settings, CancellationToken.None).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task InstallDriverAsync()
    {
        string driverDir = Path.Combine(AppContext.BaseDirectory, "driver");
        string sfInf = Path.Combine(driverDir, "SoundForkSpeaker.inf");
        string vadInf = Path.Combine(driverDir, "VirtualAudioDriver.inf");

        string? infPath = File.Exists(sfInf) ? sfInf : File.Exists(vadInf) ? vadInf : null;
        string hardwareId = File.Exists(sfInf) ? @"ROOT\SoundForkSpeaker" : @"ROOT\VirtualAudioDriver";
        if (infPath is null)
        {
            DriverStatusMessage = "No Virtual Audio Driver Package Found In driver\\. Re-run SoundFork-Setup Or Build SoundFork.Driver.";
            return;
        }

        DriverStatusMessage = string.Empty;
        if (await SoundFork.Devices.DriverInstaller.InstallDriverAsync(infPath, hardwareId, CancellationToken.None).ConfigureAwait(true))
        {
            DriverStatusMessage = "Driver Installed. Refreshing Audio Devices...";
            RefreshDevices();
        }
        else
        {
            DriverStatusMessage = "Driver Installation Was Cancelled Or Did Not Succeed.";
        }
    }

    [RelayCommand]
    private async Task UninstallDriverAsync()
    {
        string driverDir = Path.Combine(AppContext.BaseDirectory, "driver");
        bool hasSf = File.Exists(Path.Combine(driverDir, "SoundForkSpeaker.inf"));
        string infName = hasSf ? "SoundForkSpeaker.inf" : "VirtualAudioDriver.inf";
        string hardwareId = hasSf ? @"ROOT\SoundForkSpeaker" : @"ROOT\VirtualAudioDriver";

        DriverStatusMessage = string.Empty;
        if (await SoundFork.Devices.DriverInstaller.UninstallDriverAsync(hardwareId, infName, CancellationToken.None).ConfigureAwait(true))
        {
            DriverStatusMessage = "Driver Uninstalled.";
            RefreshDevices();
        }
        else
        {
            DriverStatusMessage = "Driver Uninstallation Was Cancelled Or Did Not Succeed.";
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

    private void RefreshDeviceListInternal(List<SavedDeviceState>? statesToRestore)
    {
        IReadOnlyList<AudioDeviceInfo> allRender = _deviceProvider.GetRenderDevices();
        AudioDeviceInfo? defaultRender = _deviceProvider.GetDefaultRenderDevice();

        _virtualEndpoint = _virtualDeviceProvider.FindVirtualEndpoint(allRender);
        IsVirtualDeviceInstalled = _virtualEndpoint is not null;
        IsVirtualDeviceDefault = _virtualEndpoint is not null &&
                                 defaultRender is not null &&
                                 string.Equals(_virtualEndpoint.EndpointId, defaultRender.EndpointId, StringComparison.OrdinalIgnoreCase);

        OnPropertyChanged(nameof(VirtualDeviceDisplayName));
        OnPropertyChanged(nameof(VirtualDeviceDefaultInstructions));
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

        if (statesToRestore is { Count: > 0 })
        {
            ApplyDeviceStates(statesToRestore);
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
        Dictionary<string, SavedDeviceState> merged = new(StringComparer.OrdinalIgnoreCase);
        foreach (SavedDeviceState existing in _settings.LastDevices)
        {
            if (!string.IsNullOrWhiteSpace(existing.EndpointId))
            {
                merged[existing.EndpointId] = existing;
            }
        }

        foreach (SavedDeviceState current in CaptureDeviceStates())
        {
            merged[current.EndpointId] = current;
        }

        _settings.LastDevices = [.. merged.Values];
    }

    private bool TryApplyAutoEstimatedDelays(bool updateSyncSnapshot)
    {
        Dictionary<string, int> latencies = new(StringComparer.OrdinalIgnoreCase);
        foreach (OutputDeviceViewModel dev in Devices)
        {
            if (dev.IsConnected && dev.IsSelected)
            {
                int wasapiMs = _deviceProvider.GetEstimatedLatencyMs(dev.EndpointId);
                latencies[dev.EndpointId] = Core.Dsp.LatencyCompensationCalculator.ComputeEffectiveLatencyMs(
                    wasapiMs,
                    dev.Transport,
                    dev.IsHandsFreeWarning);
            }
        }

        if (latencies.Count < 2)
        {
            return false;
        }

        Dictionary<string, int> delays = Core.Dsp.LatencyCompensationCalculator.ComputeDelays(latencies);
        bool previousSuppress = _suppressUpdates;
        _suppressUpdates = true;
        try
        {
            foreach (OutputDeviceViewModel dev in Devices)
            {
                if (delays.TryGetValue(dev.EndpointId, out int delayMs))
                {
                    dev.DelayMs = delayMs;
                    if (updateSyncSnapshot)
                    {
                        _syncDelaySnapshot[dev.EndpointId] = delayMs;
                    }
                }
            }
        }
        finally
        {
            _suppressUpdates = previousSuppress;
        }

        return true;
    }

    private void OnDeviceStateChanged(bool requiresEngineRestart)
    {
        NotifyStatusProperties();
        if (_suppressUpdates)
        {
            return;
        }

        if (requiresEngineRestart && AutoEstimateOnDeviceSelect)
        {
            List<int> selectedDelays = Devices
                .Where(d => d.IsConnected && d.IsSelected)
                .Select(d => d.DelayMs)
                .ToList();
            if (Core.Dsp.LatencyCompensationCalculator.ShouldAutoEstimateOnSelection(selectedDelays))
            {
                _ = TryApplyAutoEstimatedDelays(updateSyncSnapshot: false);
            }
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
                        ? $"{reconnectingName} Disconnected During Playback. Other Devices Will Keep Playing."
                        : string.Empty;
                    OnPropertyChanged(nameof(StatusPillText));
                });
            }
        }, CancellationToken.None);
    }

    private void NotifyStatusProperties()
    {
        OnPropertyChanged(nameof(SelectedConnectedCount));
        OnPropertyChanged(nameof(HasDevices));
        OnPropertyChanged(nameof(HasNoDevices));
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
