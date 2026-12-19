using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SoundFork.Core;
using SoundFork.Core.Engine;

namespace SoundFork.App.ViewModels;

public sealed partial class OutputDeviceViewModel : ObservableObject
{
    private readonly Action<bool> _onStateChanged;

    [ObservableProperty]
    public partial bool IsConnected { get; set; }

    [ObservableProperty]
    public partial bool IsReconnecting { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    public partial int VolumePercent { get; set; } = 85;

    [ObservableProperty]
    public partial bool IsMuted { get; set; }

    [ObservableProperty]
    public partial int DelayMs { get; set; }

    [ObservableProperty]
    public partial double PeakLevelPercent { get; set; }

    [ObservableProperty]
    public partial bool IsHandsFreeWarning { get; set; }

    public OutputDeviceViewModel(AudioDeviceInfo info, Action<bool> onStateChanged)
    {
        ArgumentNullException.ThrowIfNull(info);
        _onStateChanged = onStateChanged;

        EndpointId = info.EndpointId;
        FriendlyName = info.FriendlyName;
        Transport = info.Transport;
        IsConnected = info.IsConnected;
        IsHandsFreeWarning = info.IsHandsFreeWarning;
        BranchConfig = new OutputBranchConfig(info.EndpointId)
        {
            Volume = 0.85f,
            Muted = false,
            DelayMs = 0,
            Enabled = false
        };
    }

    public string EndpointId { get; }

    public string FriendlyName { get; }

    public DeviceTransportKind Transport { get; }

    public OutputBranchConfig BranchConfig { get; }

    public string TransportLabel => Transport switch
    {
        DeviceTransportKind.BuiltIn => "Built-In",
        DeviceTransportKind.Bluetooth => "Bluetooth",
        DeviceTransportKind.Usb => "USB",
        DeviceTransportKind.Hdmi => "HDMI",
        DeviceTransportKind.Wired => "Wired",
        _ => "Audio"
    };

    public string TransportGlyph => Transport switch
    {
        DeviceTransportKind.Bluetooth => "\uE7F6",
        DeviceTransportKind.Wired => "\uE7F6",
        DeviceTransportKind.Usb => "\uE88E",
        DeviceTransportKind.Hdmi => "\uE7F4",
        _ => "\uE7F5"
    };

    public string ConnectionStatusText => !IsConnected
        ? "Disconnected"
        : IsReconnecting
            ? "Reconnecting..."
            : "Connected";

    public string VolumeDisplay => IsConnected ? $"{VolumePercent}%" : "--";

    public string DelayDisplay => DelayMs > 0 ? $"+{DelayMs} ms" : "0 ms";

    public string TimelineSummaryText => DelayMs > 0 ? $"+{DelayMs} ms Delayed" : "Reference (0 ms)";

    public string MuteGlyph => IsMuted ? "\uE74F" : "\uE767";

    public string MuteToolTip => IsMuted ? "Unmute" : "Mute";

    public double CardOpacity => IsSelected ? 1.0 : 0.78;

    partial void OnIsConnectedChanged(bool value)
    {
        OnPropertyChanged(nameof(ConnectionStatusText));
        OnPropertyChanged(nameof(VolumeDisplay));
    }

    partial void OnIsReconnectingChanged(bool value)
    {
        OnPropertyChanged(nameof(ConnectionStatusText));
    }

    partial void OnIsSelectedChanged(bool value)
    {
        BranchConfig.Enabled = value;
        OnPropertyChanged(nameof(CardOpacity));
        _onStateChanged(true);
    }

    partial void OnVolumePercentChanged(int value)
    {
        int clamped = Math.Clamp(value, 0, 100);
        if (clamped != value)
        {
            VolumePercent = clamped;
            return;
        }

        BranchConfig.Volume = clamped / 100.0f;
        OnPropertyChanged(nameof(VolumeDisplay));
        _onStateChanged(false);
    }

    partial void OnIsMutedChanged(bool value)
    {
        BranchConfig.Muted = value;
        OnPropertyChanged(nameof(MuteGlyph));
        OnPropertyChanged(nameof(MuteToolTip));
        _onStateChanged(false);
    }

    partial void OnDelayMsChanged(int value)
    {
        int clamped = Math.Clamp(value, 0, 500);
        if (clamped != value)
        {
            DelayMs = clamped;
            return;
        }

        BranchConfig.DelayMs = clamped;
        OnPropertyChanged(nameof(DelayDisplay));
        OnPropertyChanged(nameof(TimelineSummaryText));
        _onStateChanged(false);
    }

    [RelayCommand]
    private void ToggleMute()
    {
        IsMuted = !IsMuted;
    }

    [RelayCommand]
    private void StepDelay(string deltaText)
    {
        if (int.TryParse(deltaText, out int delta))
        {
            DelayMs = Math.Clamp(DelayMs + delta, 0, 500);
        }
    }
}
