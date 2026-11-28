using Microsoft.Extensions.Logging.Abstractions;
using SoundFork.Core.Engine;
using Xunit;

namespace SoundFork.Core.Tests;

public sealed class MirroringEngineTests
{
    [Fact]
    public async Task StartAsync_ThrowsWhenCaptureEndpointSelectedAsOutput()
    {
        using FakeDeviceProvider provider = new();
        using MirroringEngine engine = new(provider, NullLogger<MirroringEngine>.Instance);

        List<OutputBranchConfig> outputs = [new("capture-1")];
        await Assert.ThrowsAsync<ArgumentException>(() =>
            engine.StartAsync("capture-1", outputs, BufferProfile.Balanced, CancellationToken.None));
    }

    [Fact]
    public async Task StartAsync_AppliesMasterVolumeOnceAndIsolatesFaultingOutput()
    {
        using FakeDeviceProvider provider = new();
        provider.CaptureSource.EndpointVolume = 0.5f;
        provider.CaptureSource.EndpointMuted = false;

        using MirroringEngine engine = new(provider, NullLogger<MirroringEngine>.Instance);
        List<OutputBranchConfig> outputs = [new("out-1"), new("out-2")];

        await engine.StartAsync("capture-1", outputs, BufferProfile.Balanced, CancellationToken.None);

        // Push one block of 1.0f samples from capture (>= 45 ms Balanced target fill)
        provider.CaptureSource.PushBlock(1.0f, frames: 2400);
        await Task.Delay(120);

        // Trigger render on both targets
        provider.Targets["out-1"].SignalBufferReady();
        provider.Targets["out-2"].SignalBufferReady();
        await Task.Delay(120);

        // Fault out-1; out-2 must remain healthy
        provider.Targets["out-1"].TriggerInvalidated();
        await Task.Delay(150);

        IReadOnlyList<OutputMeterSnapshot> snapshots = engine.GetMeterSnapshots();
        Assert.Equal(2, snapshots.Count);
        Assert.False(snapshots[0].IsConnected);
        Assert.True(snapshots[1].IsConnected);
        Assert.InRange(provider.Targets["out-2"].MaxWrittenSample, 0.45f, 0.55f);

        await engine.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task CalibrationMode_GeneratesTestClickOnActiveOutputs()
    {
        using FakeDeviceProvider provider = new();
        using MirroringEngine engine = new(provider, NullLogger<MirroringEngine>.Instance);
        List<OutputBranchConfig> outputs = [new("out-1")];

        await engine.StartAsync("capture-1", outputs, BufferProfile.Balanced, CancellationToken.None);
        engine.SetCalibrationMode(true);
        await Task.Delay(80);
        provider.Targets["out-1"].SignalBufferReady();
        await Task.Delay(80);
        engine.SetCalibrationMode(false);

        Assert.True(provider.Targets["out-1"].MaxWrittenSample > 0.05f);
        await engine.StopAsync(CancellationToken.None);
    }

    private sealed class FakeDeviceProvider : IAudioDeviceProvider
    {
        public FakeCaptureSource CaptureSource { get; } = new("capture-1");
        public Dictionary<string, FakeRenderTarget> Targets { get; } = new();

        public event Action? DevicesChanged { add { } remove { } }
        public event Action<string>? DefaultRenderDeviceChanged { add { } remove { } }

        public IReadOnlyList<AudioDeviceInfo> GetRenderDevices() => [];
        public AudioDeviceInfo? GetDefaultRenderDevice() => null;

        public IAudioCaptureSource CreateLoopbackCapture(string endpointId, BufferProfile profile) => CaptureSource;

        public IAudioRenderTarget CreateRenderTarget(string endpointId, BufferProfile profile)
        {
            FakeRenderTarget target = new(endpointId);
            Targets[endpointId] = target;
            return target;
        }

        public int GetEstimatedLatencyMs(string endpointId) => 10;

        public void Dispose() { }
    }

    private sealed class FakeCaptureSource(string endpointId) : IAudioCaptureSource
    {
        private readonly AutoResetEvent _event = new(false);
        private float _sampleValue;
        private int _pendingFrames;

        public string EndpointId => endpointId;
        public AudioFormat Format => new(48000, 2, 32, IsFloat: true);
        public WaitHandle BufferEvent => _event;
        public float EndpointVolume { get; set; } = 1.0f;
        public bool EndpointMuted { get; set; }

        public event Action? EndpointVolumeChanged { add { } remove { } }
        public event Action? StreamInvalidated { add { } remove { } }

        public void StartStream() { }
        public void StopStream() { }

        public void PushBlock(float sampleValue, int frames)
        {
            _sampleValue = sampleValue;
            Interlocked.Exchange(ref _pendingFrames, frames);
            _event.Set();
        }

        public int ReadAvailableFrames(Span<float> destinationInterleavedFloat, out bool isSilent)
        {
            int frames = Interlocked.Exchange(ref _pendingFrames, 0);
            if (frames <= 0)
            {
                isSilent = true;
                return 0;
            }

            isSilent = false;
            destinationInterleavedFloat.Slice(0, frames * 2).Fill(_sampleValue);
            return frames;
        }

        public void Dispose() => _event.Dispose();
    }

    private sealed class FakeRenderTarget(string endpointId) : IAudioRenderTarget
    {
        private readonly AutoResetEvent _event = new(false);
        public string EndpointId => endpointId;
        public AudioFormat Format => new(48000, 2, 32, IsFloat: true);
        public WaitHandle BufferEvent => _event;
        public int BufferFrameCount => 480;
        public float MaxWrittenSample { get; private set; }

        public event Action? StreamInvalidated;

        public void StartStream() { }
        public void StopStream() { }
        public int GetCurrentPaddingFrames() => 0;
        public void SignalBufferReady() => _event.Set();
        public void TriggerInvalidated() => StreamInvalidated?.Invoke();

        public int WriteFrames(ReadOnlySpan<float> sourceInterleavedFloat)
        {
            for (int i = 0; i < sourceInterleavedFloat.Length; i++)
            {
                float abs = MathF.Abs(sourceInterleavedFloat[i]);
                if (abs > MaxWrittenSample)
                {
                    MaxWrittenSample = abs;
                }
            }

            return sourceInterleavedFloat.Length / 2;
        }

        public void Dispose() => _event.Dispose();
    }
}
