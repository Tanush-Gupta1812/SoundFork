using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace SoundFork.App.Services;

public sealed class SettingsStore : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly Action<ILogger, Exception?> LogLoadFailed =
        LoggerMessage.Define(LogLevel.Warning, new EventId(1, nameof(LoadAsync)), "Failed To Load Settings; Using Defaults.");
    private static readonly Action<ILogger, Exception?> LogSaveFailed =
        LoggerMessage.Define(LogLevel.Warning, new EventId(2, nameof(SaveAsync)), "Failed To Save Settings.");

    private readonly string _filePath;
    private readonly ILogger<SettingsStore> _logger;
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private int _disposed;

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
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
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
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentNullException.ThrowIfNull(settings);

        string json = JsonSerializer.Serialize(settings, JsonOptions);
        await _saveLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            string tempPath = _filePath + ".tmp";
            await File.WriteAllTextAsync(tempPath, json, cancellationToken).ConfigureAwait(false);
            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch (IOException ex)
        {
            LogSaveFailed(_logger, ex);
        }
        finally
        {
            _saveLock.Release();
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _saveLock.Dispose();
    }
}
