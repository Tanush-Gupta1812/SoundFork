using SoundFork.Core;

namespace SoundFork.App.Services;

public sealed class AppSettings
{
    public bool StartWithWindows { get; set; }

    public bool MinimizeToTray { get; set; } = true;

    public bool RestoreLastDevices { get; set; } = true;

    public bool AutoEstimateOnDeviceSelect { get; set; } = true;

    public BufferProfile BufferProfile { get; set; } = BufferProfile.Balanced;

    public string ThemeMode { get; set; } = "Dark";

    public string? SelectedPresetName { get; set; }

    public List<AudioPreset> Presets { get; set; } = [];

    public List<SavedDeviceState> LastDevices { get; set; } = [];
}
