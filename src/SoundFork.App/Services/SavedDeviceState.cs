namespace SoundFork.App.Services;

public sealed class SavedDeviceState
{
    public string EndpointId { get; set; } = string.Empty;

    public bool IsSelected { get; set; }

    public int VolumePercent { get; set; } = 85;

    public bool IsMuted { get; set; }

    public int DelayMs { get; set; }
}
