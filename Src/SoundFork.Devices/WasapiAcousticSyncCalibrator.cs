using Microsoft.Extensions.Logging;
using SoundFork.Core;
using SoundFork.Core.Dsp;

namespace SoundFork.Devices;

/// <summary>
/// Measures real speaker-to-speaker latency differences by playing a short acoustic chirp
/// to each selected output sequentially and recording arrival time with a local physical microphone.
/// </summary>
public sealed class WasapiAcousticSyncCalibrator(
    WasapiDeviceProvider deviceProvider,
    ILogger<WasapiAcousticSyncCalibrator> logger) : IAcousticSyncCalibrator
{
    private const int PingsPerDevice = 3;
    private const int CaptureWindowMs = 650;
    private const int PrimeSilenceMs = 80;

    private static readonly Action<ILogger, string, string, int, double, Exception?> LogPingDetected =
        LoggerMessage.Define<string, string, int, double>(
            LogLevel.Information,
            new EventId(1, nameof(MeasureDeviceDelaysAsync)),
            "Acoustic Ping On {Device} Via {Mic}: {LatencyMs} ms (Confidence {Confidence:F2}).");

    private static readonly Action<ILogger, string, Exception?> LogPingMissed =
        LoggerMessage.Define<string>(
            LogLevel.Warning,
            new EventId(2, nameof(MeasureDeviceDelaysAsync)),
            "Acoustic Ping Was Not Clearly Detected On {Device}.");

    private readonly WasapiDeviceProvider _deviceProvider = deviceProvider ?? throw new ArgumentNullException(nameof(deviceProvider));
    private readonly ILogger<WasapiAcousticSyncCalibrator> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    public Task<AcousticSyncResult> MeasureDeviceDelaysAsync(
        IReadOnlyList<string> endpointIds,
        BufferProfile profile,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(endpointIds);
        if (endpointIds.Count < 2)
        {
            throw new ArgumentException("At Least Two Output Endpoints Are Required For Acoustic Sync.", nameof(endpointIds));
        }

        return Task.Run(() => MeasureInternal(endpointIds, profile, cancellationToken), cancellationToken);
    }

    private AcousticSyncResult MeasureInternal(
        IReadOnlyList<string> endpointIds,
        BufferProfile profile,
        CancellationToken cancellationToken)
    {
        var micTuple = _deviceProvider.FindCalibrationMicrophone()
            ?? throw new InvalidOperationException(
                "No Local Physical Microphone Was Found. Ensure Your PC Microphone Is Enabled (Bluetooth Headset Mics Are Skipped To Keep Stereo Playback Active).");

        (string _, string micName, Interop.IMMDevice micDevice) = micTuple;
        using WasapiCaptureSource micCapture = new(micTuple.EndpointId, micDevice, BufferProfile.LowLatency, isLoopback: false);

        int micRate = micCapture.Format.SampleRate;
        int micChannels = micCapture.Format.Channels;
        int windowFrames = (micRate * CaptureWindowMs) / 1000;

        float[] micScratch = new float[8192 * micChannels];
        float[] recordingBuffer = new float[windowFrames + micRate];
        float[] referenceChirp = AcousticChirpAnalyzer.GenerateChirp(micRate);

        int recordingEnabled = 0;
        int recordingWritePos = 0;
        using ManualResetEvent micStopEvent = new(false);
        using ManualResetEvent windowFilledEvent = new(false);

        Thread micThread = new(() =>
        {
            WaitHandle[] handles = [micCapture.BufferEvent, micStopEvent];
            while (WaitHandle.WaitAny(handles) == 0)
            {
                int frames = micCapture.ReadAvailableFrames(micScratch, out _);
                if (frames <= 0 || Volatile.Read(ref recordingEnabled) == 0)
                {
                    continue;
                }

                int pos = Volatile.Read(ref recordingWritePos);
                int toCopy = Math.Min(frames, windowFrames - pos);
                for (int f = 0; f < toCopy; f++)
                {
                    float sum = 0.0f;
                    int baseIdx = f * micChannels;
                    for (int ch = 0; ch < micChannels; ch++)
                    {
                        sum += micScratch[baseIdx + ch];
                    }

                    recordingBuffer[pos + f] = sum / micChannels;
                }

                int nextPos = pos + toCopy;
                Volatile.Write(ref recordingWritePos, nextPos);
                if (nextPos >= windowFrames)
                {
                    Volatile.Write(ref recordingEnabled, 0);
                    windowFilledEvent.Set();
                }
            }
        })
        {
            Name = "SoundFork-AcousticMic",
            IsBackground = true
        };

        micCapture.StartStream();
        micThread.Start();

        try
        {
            Thread.Sleep(120); // Allow initial mic stream packets to stabilize.
            Dictionary<string, int> measuredLatencies = new(StringComparer.OrdinalIgnoreCase);

            foreach (string endpointId in endpointIds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string friendlyName = _deviceProvider.GetFriendlyNameOrId(endpointId);
                int medianMs = MeasureSingleEndpoint(
                    endpointId,
                    friendlyName,
                    micName,
                    profile,
                    micRate,
                    referenceChirp,
                    recordingBuffer,
                    windowFrames,
                    ref recordingEnabled,
                    ref recordingWritePos,
                    windowFilledEvent,
                    cancellationToken);
                measuredLatencies[endpointId] = medianMs;
            }

            Dictionary<string, int> delays = LatencyCompensationCalculator.ComputeDelays(measuredLatencies);
            return new AcousticSyncResult(delays, measuredLatencies, micName);
        }
        finally
        {
            micStopEvent.Set();
            micThread.Join(TimeSpan.FromSeconds(2));
            try
            {
                micCapture.StopStream();
            }
            catch (Exception)
            {
                // Ignore stop errors during teardown.
            }
        }
    }

    private int MeasureSingleEndpoint(
        string endpointId,
        string friendlyName,
        string micName,
        BufferProfile profile,
        int micRate,
        float[] referenceChirp,
        float[] recordingBuffer,
        int windowFrames,
        ref int recordingEnabled,
        ref int recordingWritePos,
        ManualResetEvent windowFilledEvent,
        CancellationToken cancellationToken)
    {
        using IAudioRenderTarget target = _deviceProvider.CreateRenderTarget(endpointId, profile);
        int outRate = target.Format.SampleRate;
        int outChannels = target.Format.Channels;
        float[] outChirpMono = AcousticChirpAnalyzer.GenerateChirp(outRate);
        float[] outScratch = new float[Math.Max(target.BufferFrameCount, 4096) * outChannels];

        int primeFrames = (outRate * PrimeSilenceMs) / 1000;
        List<int> validHits = [];

        target.StartStream();
        try
        {
            for (int ping = 0; ping < PingsPerDevice; ping++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Array.Clear(recordingBuffer, 0, windowFrames);
                windowFilledEvent.Reset();

                int primeRemaining = primeFrames;
                int chirpCursor = 0;
                bool recordingStarted = false;

                while (!windowFilledEvent.WaitOne(0))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!target.BufferEvent.WaitOne(500))
                    {
                        break;
                    }

                    int padding = target.GetCurrentPaddingFrames();
                    int framesToWrite = target.BufferFrameCount - padding;
                    if (framesToWrite <= 0)
                    {
                        continue;
                    }

                    if (framesToWrite > outScratch.Length / outChannels)
                    {
                        framesToWrite = outScratch.Length / outChannels;
                    }

                    Span<float> span = outScratch.AsSpan(0, framesToWrite * outChannels);
                    span.Clear();

                    if (primeRemaining > 0)
                    {
                        primeRemaining = Math.Max(0, primeRemaining - framesToWrite);
                    }
                    else
                    {
                        if (!recordingStarted)
                        {
                            Volatile.Write(ref recordingWritePos, 0);
                            Volatile.Write(ref recordingEnabled, 1);
                            recordingStarted = true;
                        }

                        if (chirpCursor < outChirpMono.Length)
                        {
                            int framesFromChirp = Math.Min(framesToWrite, outChirpMono.Length - chirpCursor);
                            for (int f = 0; f < framesFromChirp; f++)
                            {
                                float sample = outChirpMono[chirpCursor + f];
                                int baseIdx = f * outChannels;
                                for (int ch = 0; ch < outChannels; ch++)
                                {
                                    span[baseIdx + ch] = sample;
                                }
                            }

                            chirpCursor += framesFromChirp;
                        }
                    }

                    target.WriteFrames(span);
                }

                // Wait slightly if capture window hasn't finished filling yet.
                if (recordingStarted && Volatile.Read(ref recordingWritePos) < windowFrames)
                {
                    windowFilledEvent.WaitOne(800);
                }

                Volatile.Write(ref recordingEnabled, 0);
                int? detectedMs = AcousticChirpAnalyzer.FindPeakLatencyMs(
                    recordingBuffer.AsSpan(0, windowFrames),
                    micRate,
                    referenceChirp,
                    minLatencyMs: 5,
                    maxLatencyMs: 580,
                    out double confidence);

                if (detectedMs is int ms)
                {
                    validHits.Add(ms);
                    LogPingDetected(_logger, friendlyName, micName, ms, confidence, null);
                }
                else
                {
                    LogPingMissed(_logger, friendlyName, null);
                }

                Thread.Sleep(120);
            }
        }
        finally
        {
            Volatile.Write(ref recordingEnabled, 0);
            try
            {
                target.StopStream();
            }
            catch (Exception)
            {
                // Ignore stop errors during teardown.
            }
        }

        if (validHits.Count == 0)
        {
            throw new InvalidOperationException(
                $"Could Not Hear The Calibration Chirp On '{friendlyName}' Using '{micName}'. Turn Up Speaker Volume And Ensure The Speakers Are Audible To Your Mic.");
        }

        return AcousticChirpAnalyzer.ComputeMedian(validHits);
    }
}
