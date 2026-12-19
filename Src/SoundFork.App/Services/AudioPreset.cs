namespace SoundFork.App.Services;

public sealed class AudioPreset
{
    public string Name { get; set; } = string.Empty;

    public List<SavedDeviceState> Devices { get; set; } = [];
}
