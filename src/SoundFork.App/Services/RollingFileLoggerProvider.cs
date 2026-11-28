using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;

namespace SoundFork.App.Services;

/// <summary>
/// Non-blocking rolling file logger using a bounded channel and background writer.
/// Rotates at 2 MB and retains up to 3 archived log files.
/// </summary>
public sealed class RollingFileLoggerProvider : ILoggerProvider
{
    private const long MaxFileBytes = 2 * 1024 * 1024;
    private const int MaxArchivedFiles = 3;

    private readonly string _logDirectory;
    private readonly string _activeLogPath;
    private readonly Channel<string> _channel;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _writerTask;

    public RollingFileLoggerProvider(string? logDirectory = null)
    {
        _logDirectory = logDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SoundFork",
            "Logs");
        Directory.CreateDirectory(_logDirectory);
        _activeLogPath = Path.Combine(_logDirectory, "soundfork.log");

        _channel = Channel.CreateBounded<string>(new BoundedChannelOptions(2048)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

        _writerTask = Task.Run(WriteLoopAsync);
    }

    public string LogDirectory => _logDirectory;

    public ILogger CreateLogger(string categoryName) => new FileLogger(categoryName, _channel.Writer);

    public async Task ExportLogsAsync(string destinationFilePath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationFilePath);
        if (File.Exists(_activeLogPath))
        {
            await using FileStream src = new(_activeLogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            await using FileStream dst = new(destinationFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
            await src.CopyToAsync(dst, cancellationToken).ConfigureAwait(false);
        }
    }

    public void Dispose()
    {
        _channel.Writer.TryComplete();
        _cts.Cancel();
        try
        {
            _writerTask.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // Ignore shutdown cancellation.
        }

        _cts.Dispose();
    }

    private async Task WriteLoopAsync()
    {
        try
        {
            await foreach (string entry in _channel.Reader.ReadAllAsync(_cts.Token).ConfigureAwait(false))
            {
                RotateIfNeeded();
                await File.AppendAllTextAsync(_activeLogPath, entry + Environment.NewLine, Encoding.UTF8, _cts.Token)
                    .ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }

    private void RotateIfNeeded()
    {
        FileInfo info = new(_activeLogPath);
        if (!info.Exists || info.Length < MaxFileBytes)
        {
            return;
        }

        for (int i = MaxArchivedFiles; i >= 1; i--)
        {
            string src = i == 1
                ? _activeLogPath
                : Path.Combine(_logDirectory, $"soundfork.{i - 1}.log");
            string dst = Path.Combine(_logDirectory, $"soundfork.{i}.log");

            if (File.Exists(dst))
            {
                File.Delete(dst);
            }

            if (File.Exists(src))
            {
                File.Move(src, dst);
            }
        }
    }

    private sealed class FileLogger(string category, ChannelWriter<string> writer) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            string message = formatter(state, exception);
            string line = exception is null
                ? $"{DateTimeOffset.UtcNow:O} [{logLevel}] {category}: {message}"
                : $"{DateTimeOffset.UtcNow:O} [{logLevel}] {category}: {message} | {exception.GetType().Name}: {exception.Message}";

            writer.TryWrite(line);
        }
    }
}
