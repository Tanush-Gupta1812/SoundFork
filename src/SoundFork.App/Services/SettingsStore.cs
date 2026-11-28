using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace SoundFork.App.Services;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly Action<ILogger, Exception?> LogLoadFailed =
        LoggerMessage.Define(LogLevel.Warning, new EventId(1, nameof(LoadAsync)), "Failed to load settings; using defaults.");
    private static readonly Action<ILogger, Exception?> LogSaveFailed =
        LoggerMessage.Define(LogLevel.Warning, new EventId(2, nameof(SaveAsync)), "Failed to save settings.");

    private readonly string _filePath;
    private readonly ILogger<SettingsStore> _logger;

    public SettingsStore(ILogger<SettingsStore> logger, string? settingsDirectory = null)
    {
        _logger = logger;
        string dir = settingsDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SoundFork");
        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, "settings.json");
    }

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return new AppSettings();
        }

        try
        {
            await using FileStream stream = File.OpenRead(_filePath);
            AppSettings? loaded = await JsonSerializer.DeserializeAsync<AppSettings>(stream, JsonOptions, cancellationToken)
                .ConfigureAwait(false);
            return loaded ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            LogLoadFailed(_logger, ex);
            return new AppSettings();
        }
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        try
        {
            await using FileStream stream = File.Create(_filePath);
            await JsonSerializer.SerializeAsync(stream, settings, JsonOptions, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (IOException ex)
        {
            LogSaveFailed(_logger, ex);
        }
    }
}
