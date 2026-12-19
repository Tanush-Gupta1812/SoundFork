using SoundFork.Core.Dsp;

namespace SoundFork.Core.Engine;

/// <summary>
/// Independent per-device audio render pipeline with its own lock-free ring buffer,
/// adaptive drift-compensating resampler, delay line, volume/mute, and level meter.
/// </summary>
public sealed class OutputPipeline : IDisposable
{
    private const int MaxCaptureBlockFrames = 8192;

    private readonly OutputBranchConfig _config;
    private readonly IAudioRenderTarget _target;
    private readonly AudioFormat _captureFormat;
    private readonly SpscFloatRingBuffer _ring;
    private readonly CubicResampler _resampler;
    private readonly DriftController _driftController;
    private readonly DelayLine _delayLine;
    private readonly LevelMeter _meter;
    private readonly int _targetFillFrames;
    private readonly double _baseRateRatio;

    private readonly float[] _captureRemapScratch;
    private readonly float[] _renderScratch;
    private readonly ManualResetEvent _stopEvent;
    private readonly WaitHandle[] _waitHandles;
    private readonly AutoResetEvent _controlSignal;
    private readonly Thread _renderThread;

    private int _faulted;
    private int _disposed;
    private double _lastFillRatio;

    public OutputPipeline(
        OutputBranchConfig config,
        IAudioRenderTarget target,
        AudioFormat captureFormat,
        BufferProfile profile,
        AutoResetEvent controlSignal)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _target = target ?? throw new ArgumentNullException(nameof(target));
        _captureFormat = captureFormat;
        _controlSignal = controlSignal ?? throw new ArgumentNullException(nameof(controlSignal));

        int targetMs = profile switch
        {
            BufferProfile.LowLatency => 45,
            BufferProfile.Balanced => 85,
            BufferProfile.Stable => 165,
            _ => 85
        };

        _targetFillFrames = Math.Max(256, (captureFormat.SampleRate * targetMs) / 1000);
        int ringMinFrames = Math.Max(8192, _targetFillFrames * 6);
        int targetChannels = target.Format.Channels;

        _ring = new SpscFloatRingBuffer(ringMinFrames, targetChannels);
        _resampler = new CubicResampler(targetChannels);
        _driftController = new DriftController();
        _delayLine = new DelayLine(target.Format.SampleRate, targetChannels);
        _meter = new LevelMeter();

        _baseRateRatio = captureFormat.SampleRate / (double)target.Format.SampleRate;
        _captureRemapScratch = new float[MaxCaptureBlockFrames * targetChannels];
        _renderScratch = new float[Math.Max(target.BufferFrameCount, 4096) * targetChannels];

        _stopEvent = new ManualResetEvent(false);
        _waitHandles = [target.BufferEvent, _stopEvent];
        _target.StreamInvalidated += OnStreamInvalidated;

        _renderThread = new Thread(RenderLoop)
        {
            Name = $"SoundFork-Render-{config.EndpointId}",
            IsBackground = true,
            Priority = ThreadPriority.Highest
        };
    }

    public string EndpointId => _config.EndpointId;

    public bool IsFaulted => Volatile.Read(ref _faulted) != 0;

    public OutputMeterSnapshot GetSnapshot(bool isReconnecting)
    {
        return new OutputMeterSnapshot(
            _config.EndpointId,
            _meter.PeakLevel,
            !IsFaulted,
            isReconnecting,
            Volatile.Read(ref _lastFillRatio),
            _driftController.CurrentDriftPpm);
    }

    public void Start()
    {
        _target.StartStream();
        _renderThread.Start();
    }

    /// <summary>
    /// Called only from the single capture thread. Zero allocations.
    /// </summary>
    public void EnqueueFromCapture(ReadOnlySpan<float> captureInterleaved, int frameCount)
    {
        if (IsFaulted || !_config.Enabled || frameCount <= 0)
        {
            return;
        }

        int targetChannels = _target.Format.Channels;
        int offset = 0;
        while (offset < frameCount)
        {
            int chunk = Math.Min(frameCount - offset, MaxCaptureBlockFrames);
            ReadOnlySpan<float> srcChunk = captureInterleaved.Slice(
                offset * _captureFormat.Channels,
                chunk * _captureFormat.Channels);

            if (_captureFormat.Channels == targetChannels)
            {
                _ring.Write(srcChunk);
            }
            else
            {
                Span<float> dstChunk = _captureRemapScratch.AsSpan(0, chunk * targetChannels);
                SampleFormatConverter.RemapChannels(
                    srcChunk,
                    _captureFormat.Channels,
                    dstChunk,
                    targetChannels,
                    chunk);
                _ring.Write(dstChunk);
            }

            offset += chunk;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _target.StreamInvalidated -= OnStreamInvalidated;
        _stopEvent.Set();
        if (_renderThread.IsAlive)
        {
            _renderThread.Join(TimeSpan.FromSeconds(2));
        }

        try
        {
            _target.StopStream();
        }
        catch (Exception)
        {
            // Target may already be invalidated on disconnect.
        }

        _target.Dispose();
        _stopEvent.Dispose();
    }

    private void OnStreamInvalidated()
    {
        Volatile.Write(ref _faulted, 1);
        _controlSignal.Set();
    }

    private void RenderLoop()
    {
        try
        {
            int targetChannels = _target.Format.Channels;
            int bufferFrames = _target.BufferFrameCount;
            bool primed = false;

            while (true)
            {
                int signaled = WaitHandle.WaitAny(_waitHandles);
                if (signaled == 1 || Volatile.Read(ref _faulted) != 0)
                {
                    break;
                }

                int padding = _target.GetCurrentPaddingFrames();
                int framesToWrite = bufferFrames - padding;
                if (framesToWrite <= 0)
                {
                    continue;
                }

                if (framesToWrite > _renderScratch.Length / targetChannels)
                {
                    framesToWrite = _renderScratch.Length / targetChannels;
                }

                int fillFrames = _ring.AvailableReadFrames;
                Volatile.Write(ref _lastFillRatio, fillFrames / (double)_targetFillFrames);

                Span<float> renderSpan = _renderScratch.AsSpan(0, framesToWrite * targetChannels);
                if (!primed)
                {
                    if (fillFrames < _targetFillFrames)
                    {
                        renderSpan.Clear();
                        _meter.Process(renderSpan);
                        _target.WriteFrames(renderSpan);
                        continue;
                    }

                    primed = true;
                }

                int maxHealthyFillFrames = (_targetFillFrames * 2) + bufferFrames;
                if (fillFrames > maxHealthyFillFrames)
                {
                    _ring.DiscardFrames(fillFrames - _targetFillFrames);
                    _resampler.Reset();
                    _driftController.Reset();
                    fillFrames = _ring.AvailableReadFrames;
                }

                double driftFactor = _driftController.Update(fillFrames, _targetFillFrames);
                double stepRatio = _baseRateRatio * driftFactor;
                int neededInputFrames = (int)Math.Ceiling(framesToWrite * stepRatio) + 4;

                if (fillFrames < neededInputFrames)
                {
                    // Re-prime cleanly to _targetFillFrames on underrun instead of drifting out of phase.
                    primed = false;
                    _resampler.Reset();
                    _driftController.Reset();
                    renderSpan.Clear();
                    _meter.Process(renderSpan);
                    _target.WriteFrames(renderSpan);
                    continue;
                }

                _resampler.PullFromRing(_ring, renderSpan, framesToWrite, stepRatio);

                _delayLine.DelayMs = _config.DelayMs;
                _delayLine.Process(renderSpan, framesToWrite);

                bool muted = _config.Muted || !_config.Enabled;
                float gain = muted ? 0.0f : _config.Volume;
                if (gain == 0.0f)
                {
                    renderSpan.Clear();
                }
                else if (gain < 0.9999f)
                {
                    for (int i = 0; i < renderSpan.Length; i++)
                    {
                        renderSpan[i] *= gain;
                    }
                }

                _meter.Process(renderSpan);
                _target.WriteFrames(renderSpan);
            }
        }
        catch (Exception)
        {
            // Never allow an exception to escape an audio thread; signal control thread without allocating or logging here.
            Volatile.Write(ref _faulted, 1);
            _controlSignal.Set();
        }
    }
}
