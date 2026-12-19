using Microsoft.Extensions.Logging;

namespace SoundFork.Core.Engine;

/// <summary>
/// Orchestrates one loopback capture source feeding independent per-device output pipelines,
/// applying master endpoint volume/mute once and isolating/reconnecting per-device faults.
/// </summary>
public sealed class MirroringEngine : IDisposable
{
    private const int CaptureScratchFrames = 8192;

    private static readonly Action<ILogger, string, int, BufferProfile, Exception?> LogEngineStarted =
        LoggerMessage.Define<string, int, BufferProfile>(
            LogLevel.Information,
            new EventId(1, nameof(StartAsync)),
            "MirroringEngine Started On Capture {CaptureId} With {OutputCount} Outputs (Profile: {Profile}).");

    private static readonly Action<ILogger, Exception?> LogEngineStopped =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(2, nameof(StopAsync)),
            "MirroringEngine Stopped.");

    private static readonly Action<ILogger, Exception?> LogCaptureStopThrew =
        LoggerMessage.Define(
            LogLevel.Debug,
            new EventId(3, nameof(StopCaptureInternal)),
            "Capture Source Stop Threw During Teardown.");

    private static readonly Action<ILogger, string, Exception?> LogOutputStarted =
        LoggerMessage.Define<string>(
            LogLevel.Information,
            new EventId(4, nameof(TryStartSingleOutputInternal)),
            "Output Pipeline Started For {EndpointId}.");

    private static readonly Action<ILogger, string, Exception?> LogOutputStartFailed =
        LoggerMessage.Define<string>(
            LogLevel.Warning,
            new EventId(5, nameof(TryStartSingleOutputInternal)),
            "Failed To Start Output {EndpointId}; Scheduling Reconnect.");

    private static readonly Action<ILogger, Exception?> LogCaptureRestarting =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(6, nameof(WatchdogLoopAsync)),
            "Capture Stream Invalidated; Restarting Capture And Output Pipelines.");

    private static readonly Action<ILogger, Exception?> LogCaptureRestartFailed =
        LoggerMessage.Define(
            LogLevel.Error,
            new EventId(7, nameof(WatchdogLoopAsync)),
            "Failed To Restart Capture Stream; Will Retry.");

    private static readonly Action<ILogger, string, Exception?> LogOutputFaulted =
        LoggerMessage.Define<string>(
            LogLevel.Warning,
            new EventId(8, nameof(WatchdogLoopAsync)),
            "Output {EndpointId} Faulted; Disposing And Scheduling Reconnect.");

    private readonly IAudioDeviceProvider _deviceProvider;
    private readonly ILogger<MirroringEngine> _logger;
    private readonly Lock _stateLock = new();
    private readonly AutoResetEvent _controlSignal = new(false);
    private readonly List<OutputBranchConfig> _configs = [];
    private readonly Dictionary<string, OutputPipeline> _pipelines = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTimeOffset> _nextReconnectUtc = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _reconnectAttempts = new(StringComparer.OrdinalIgnoreCase);
    private OutputPipeline[] _activePipelinesSnapshot = [];

    private IAudioCaptureSource? _captureSource;
    private Thread? _captureThread;
    private ManualResetEvent? _captureStopEvent;
    private float[] _captureScratch = [];
    private BufferProfile _profile = BufferProfile.Balanced;
    private string? _captureEndpointId;
    private int _captureFaulted;
    private int _running;
    private int _disposed;
    private CancellationTokenSource? _watchdogCts;
    private Task? _watchdogTask;
    private int _calibrationActive;
    private CancellationTokenSource? _calibrationCts;
    private Task? _calibrationTask;

    public MirroringEngine(IAudioDeviceProvider deviceProvider, ILogger<MirroringEngine> logger)
    {
        _deviceProvider = deviceProvider ?? throw new ArgumentNullException(nameof(deviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public bool IsRunning => Volatile.Read(ref _running) != 0;

    public async Task StartAsync(
        string captureEndpointId,
        IReadOnlyList<OutputBranchConfig> outputConfigs,
        BufferProfile profile,
        CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(captureEndpointId);
        ArgumentNullException.ThrowIfNull(outputConfigs);

        foreach (OutputBranchConfig cfg in outputConfigs)
        {
            if (string.Equals(cfg.EndpointId, captureEndpointId, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    $"Feedback Loop Prevented: Capture Endpoint '{captureEndpointId}' Cannot Be Selected As An Output.",
                    nameof(outputConfigs));
            }
        }

        await StopAsync(cancellationToken).ConfigureAwait(false);

        lock (_stateLock)
        {
            _captureEndpointId = captureEndpointId;
            _profile = profile;
            _configs.Clear();
            _configs.AddRange(outputConfigs);
            _nextReconnectUtc.Clear();

            StartCaptureInternal(captureEndpointId, profile);
            StartAllOutputsInternal();

            _watchdogCts = new CancellationTokenSource();
            CancellationToken watchdogToken = _watchdogCts.Token;
            _watchdogTask = Task.Run(() => WatchdogLoopAsync(watchdogToken), CancellationToken.None);
            Volatile.Write(ref _running, 1);
        }

        LogEngineStarted(_logger, captureEndpointId, outputConfigs.Count, profile, null);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        SetCalibrationMode(false);

        Task? watchdog;
        CancellationTokenSource? cts;

        lock (_stateLock)
        {
            if (Volatile.Read(ref _running) == 0 && _captureSource is null)
            {
                return;
            }

            Volatile.Write(ref _running, 0);
            cts = _watchdogCts;
            watchdog = _watchdogTask;
            _watchdogCts = null;
            _watchdogTask = null;
        }

        if (cts is not null)
        {
            await cts.CancelAsync().ConfigureAwait(false);
            _controlSignal.Set();
        }

        if (watchdog is not null)
        {
            try
            {
                await watchdog.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Expected on shutdown.
            }
        }

        cts?.Dispose();

        lock (_stateLock)
        {
            StopCaptureInternal();
            StopAllOutputsInternal();
        }

        LogEngineStopped(_logger, null);
    }

    public IReadOnlyList<OutputMeterSnapshot> GetMeterSnapshots()
    {
        lock (_stateLock)
        {
            List<OutputMeterSnapshot> snapshots = new(_configs.Count);
            foreach (OutputBranchConfig cfg in _configs)
            {
                if (_pipelines.TryGetValue(cfg.EndpointId, out OutputPipeline? pipeline))
                {
                    snapshots.Add(pipeline.GetSnapshot(_nextReconnectUtc.ContainsKey(cfg.EndpointId)));
                }
                else
                {
                    snapshots.Add(new OutputMeterSnapshot(
                        cfg.EndpointId,
                        0.0f,
                        false,
                        _nextReconnectUtc.ContainsKey(cfg.EndpointId),
                        0.0,
                        0.0));
                }
            }

            return snapshots;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        SetCalibrationMode(false);
        _watchdogCts?.Cancel();
        _controlSignal.Set();

        lock (_stateLock)
        {
            StopCaptureInternal();
            StopAllOutputsInternal();
        }

        _watchdogCts?.Dispose();
        _controlSignal.Dispose();
    }

    public void SetCalibrationMode(bool enabled)
    {
        Volatile.Write(ref _calibrationActive, enabled ? 1 : 0);
        lock (_stateLock)
        {
            if (enabled && _calibrationTask is null && Volatile.Read(ref _running) != 0)
            {
                _calibrationCts = new CancellationTokenSource();
                CancellationToken token = _calibrationCts.Token;
                _calibrationTask = Task.Run(() => CalibrationLoopAsync(token), CancellationToken.None);
            }
            else if (!enabled && _calibrationCts is not null)
            {
                _calibrationCts.Cancel();
                _calibrationCts.Dispose();
                _calibrationCts = null;
                _calibrationTask = null;
            }
        }
    }

    private void StartCaptureInternal(string captureEndpointId, BufferProfile profile)
    {
        Volatile.Write(ref _captureFaulted, 0);
        IAudioCaptureSource capture = _deviceProvider.CreateLoopbackCapture(captureEndpointId, profile);
        capture.StreamInvalidated += OnCaptureInvalidated;

        _captureSource = capture;
        _captureScratch = new float[CaptureScratchFrames * capture.Format.Channels];
        _captureStopEvent = new ManualResetEvent(false);

        _captureThread = new Thread(CaptureLoop)
        {
            Name = "SoundFork-Capture",
            IsBackground = true,
            Priority = ThreadPriority.Highest
        };

        capture.StartStream();
        _captureThread.Start();
    }

    private void StopCaptureInternal()
    {
        _captureStopEvent?.Set();
        if (_captureThread is not null && _captureThread.IsAlive)
        {
            _captureThread.Join(TimeSpan.FromSeconds(2));
        }

        _captureThread = null;

        if (_captureSource is not null)
        {
            _captureSource.StreamInvalidated -= OnCaptureInvalidated;
            try
            {
                _captureSource.StopStream();
            }
            catch (Exception ex)
            {
                LogCaptureStopThrew(_logger, ex);
            }

            _captureSource.Dispose();
            _captureSource = null;
        }

        _captureStopEvent?.Dispose();
        _captureStopEvent = null;
    }

    private void StartAllOutputsInternal()
    {
        if (_captureSource is null)
        {
            return;
        }

        foreach (OutputBranchConfig cfg in _configs)
        {
            TryStartSingleOutputInternal(cfg);
        }
    }

    private void TryStartSingleOutputInternal(OutputBranchConfig cfg)
    {
        if (_captureSource is null)
        {
            return;
        }

        try
        {
            IAudioRenderTarget target = _deviceProvider.CreateRenderTarget(cfg.EndpointId, _profile);
            OutputPipeline pipeline = new(cfg, target, _captureSource.Format, _profile, _controlSignal);
            pipeline.Start();
            _pipelines[cfg.EndpointId] = pipeline;
            _nextReconnectUtc.Remove(cfg.EndpointId);
            _reconnectAttempts.Remove(cfg.EndpointId);
            RefreshPipelineSnapshotInternal();
            LogOutputStarted(_logger, cfg.EndpointId, null);
        }
        catch (Exception ex)
        {
            int attempt = _reconnectAttempts.TryGetValue(cfg.EndpointId, out int prev) ? prev + 1 : 1;
            _reconnectAttempts[cfg.EndpointId] = attempt;
            int delaySeconds = Math.Min(15, 1 << Math.Min(attempt - 1, 4));
            if (attempt <= 2)
            {
                LogOutputStartFailed(_logger, cfg.EndpointId, ex);
            }

            _nextReconnectUtc[cfg.EndpointId] = DateTimeOffset.UtcNow.AddSeconds(delaySeconds);
        }
    }

    private void StopAllOutputsInternal()
    {
        Volatile.Write(ref _activePipelinesSnapshot, []);
        foreach (OutputPipeline pipeline in _pipelines.Values)
        {
            pipeline.Dispose();
        }

        _pipelines.Clear();
    }

    private void RefreshPipelineSnapshotInternal()
    {
        OutputPipeline[] snapshot = [.. _pipelines.Values];
        Volatile.Write(ref _activePipelinesSnapshot, snapshot);
    }

    private void OnCaptureInvalidated()
    {
        Volatile.Write(ref _captureFaulted, 1);
        _controlSignal.Set();
    }

    private void CaptureLoop()
    {
        IAudioCaptureSource? capture = _captureSource;
        ManualResetEvent? stopEvent = _captureStopEvent;
        if (capture is null || stopEvent is null)
        {
            return;
        }

        WaitHandle[] handles = [capture.BufferEvent, stopEvent];
        int channels = capture.Format.Channels;

        try
        {
            while (true)
            {
                int signaled = WaitHandle.WaitAny(handles);
                if (signaled == 1 || Volatile.Read(ref _captureFaulted) != 0)
                {
                    break;
                }

                int framesRead = capture.ReadAvailableFrames(_captureScratch, out bool isSilent);
                if (framesRead <= 0)
                {
                    continue;
                }

                int sampleCount = framesRead * channels;
                Span<float> span = _captureScratch.AsSpan(0, sampleCount);

                // When calibration test click is active, suppress live capture audio so only the test click plays.
                if (Volatile.Read(ref _calibrationActive) != 0)
                {
                    continue;
                }

                // Apply virtual/default speaker's Windows volume & mute once as master control.
                bool masterMuted = capture.EndpointMuted;
                float masterVol = capture.EndpointVolume;
                if (isSilent || masterMuted || masterVol <= 0.0001f)
                {
                    span.Clear();
                }
                else if (masterVol < 0.9999f)
                {
                    for (int i = 0; i < sampleCount; i++)
                    {
                        span[i] *= masterVol;
                    }
                }

                OutputPipeline[] pipelines = Volatile.Read(ref _activePipelinesSnapshot);
                for (int i = 0; i < pipelines.Length; i++)
                {
                    pipelines[i].EnqueueFromCapture(span, framesRead);
                }
            }
        }
        catch (Exception)
        {
            Volatile.Write(ref _captureFaulted, 1);
            _controlSignal.Set();
        }
    }

    private async Task WatchdogLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            _controlSignal.WaitOne(1000);
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            lock (_stateLock)
            {
                if (Volatile.Read(ref _running) == 0)
                {
                    continue;
                }

                if (Volatile.Read(ref _captureFaulted) != 0 && _captureEndpointId is not null)
                {
                    LogCaptureRestarting(_logger, null);
                    StopCaptureInternal();
                    StopAllOutputsInternal();
                    try
                    {
                        StartCaptureInternal(_captureEndpointId, _profile);
                        StartAllOutputsInternal();
                    }
                    catch (Exception ex)
                    {
                        LogCaptureRestartFailed(_logger, ex);
                        Volatile.Write(ref _captureFaulted, 1);
                    }

                    continue;
                }

                foreach (OutputBranchConfig cfg in _configs)
                {
                    if (_pipelines.TryGetValue(cfg.EndpointId, out OutputPipeline? existing) && existing.IsFaulted)
                    {
                        LogOutputFaulted(_logger, cfg.EndpointId, null);
                        _pipelines.Remove(cfg.EndpointId);
                        RefreshPipelineSnapshotInternal();
                        existing.Dispose();
                        _nextReconnectUtc[cfg.EndpointId] = DateTimeOffset.UtcNow.AddSeconds(1);
                    }

                    if (!_pipelines.ContainsKey(cfg.EndpointId) &&
                        _nextReconnectUtc.TryGetValue(cfg.EndpointId, out DateTimeOffset retryAt) &&
                        DateTimeOffset.UtcNow >= retryAt)
                    {
                        TryStartSingleOutputInternal(cfg);
                    }
                }
            }

            await Task.Yield();
        }
    }

    private async Task CalibrationLoopAsync(CancellationToken cancellationToken)
    {
        const int sampleRate = 48000;
        const int channels = 2;
        const int blockFrames = 480; // 10 ms
        const int clickPeriodFrames = 36000; // 750 ms
        const int clickDurationFrames = 720; // 15 ms

        float[] buffer = new float[blockFrames * channels];
        int frameCounter = 0;

        using PeriodicTimer timer = new(TimeSpan.FromMilliseconds(10));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                if (Volatile.Read(ref _calibrationActive) == 0)
                {
                    break;
                }

                for (int f = 0; f < blockFrames; f++)
                {
                    int posInPeriod = frameCounter % clickPeriodFrames;
                    float sample = 0.0f;
                    if (posInPeriod < clickDurationFrames)
                    {
                        double env = Math.Sin(Math.PI * posInPeriod / clickDurationFrames);
                        double osc = Math.Sin(2.0 * Math.PI * 1000.0 * posInPeriod / sampleRate);
                        sample = (float)(0.35 * env * osc);
                    }

                    buffer[f * channels] = sample;
                    buffer[(f * channels) + 1] = sample;
                    frameCounter++;
                }

                OutputPipeline[] pipelines = Volatile.Read(ref _activePipelinesSnapshot);
                for (int i = 0; i < pipelines.Length; i++)
                {
                    pipelines[i].EnqueueFromCapture(buffer, blockFrames);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when calibration stops.
        }
    }
}
