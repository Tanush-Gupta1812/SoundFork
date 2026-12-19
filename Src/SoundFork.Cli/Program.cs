using Microsoft.Extensions.Logging;
using SoundFork.Core;
using SoundFork.Core.Engine;
using SoundFork.Devices;

namespace SoundFork.Cli;

internal static class Program
{
    private static async Task<int> Main()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddSimpleConsole(options =>
            {
                options.SingleLine = true;
                options.TimestampFormat = "HH:mm:ss ";
            });
        });

        ILogger<WasapiDeviceProvider> deviceLogger = loggerFactory.CreateLogger<WasapiDeviceProvider>();
        ILogger<MirroringEngine> engineLogger = loggerFactory.CreateLogger<MirroringEngine>();

        using WasapiDeviceProvider deviceProvider = new(deviceLogger);
        using MirroringEngine engine = new(deviceProvider, engineLogger);

        AudioDeviceInfo? defaultDevice = deviceProvider.GetDefaultRenderDevice();
        if (defaultDevice is null)
        {
            Console.WriteLine("No Active Default Render Device Found.");
            return 1;
        }

        IReadOnlyList<AudioDeviceInfo> allDevices = deviceProvider.GetRenderDevices();
        List<AudioDeviceInfo> candidates = allDevices
            .Where(d => !string.Equals(d.EndpointId, defaultDevice.EndpointId, StringComparison.OrdinalIgnoreCase))
            .ToList();

        Console.WriteLine($"Capture Source (Windows Default): {defaultDevice.FriendlyName} [{defaultDevice.Transport}]");
        Console.WriteLine("Note: The Default/Source Device Itself Cannot Be Delayed By SoundFork.");
        Console.WriteLine();

        if (candidates.Count == 0)
        {
            Console.WriteLine("No Other Active Render Devices Found To Mirror To.");
            return 1;
        }

        Console.WriteLine("Available Output Devices:");
        for (int i = 0; i < candidates.Count; i++)
        {
            AudioDeviceInfo dev = candidates[i];
            string hfpTag = dev.IsHandsFreeWarning ? " [WARNING: Hands-Free Mono]" : string.Empty;
            string fmt = dev.MixFormat is { } f ? $"{f.SampleRate}Hz/{f.Channels}ch" : "Unknown";
            Console.WriteLine($"  [{i}] {dev.FriendlyName} ({dev.Transport}, {fmt}){hfpTag}");
        }

        Console.Write("Select Target Indices (Comma-Separated, e.g., 0 Or 0,1): ");
        string? selectionInput = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(selectionInput))
        {
            Console.WriteLine("No Targets Selected.");
            return 0;
        }

        List<OutputBranchConfig> selectedOutputs = [];
        foreach (string token in selectionInput.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(token, out int idx) && idx >= 0 && idx < candidates.Count)
            {
                selectedOutputs.Add(new OutputBranchConfig(candidates[idx].EndpointId));
            }
        }

        if (selectedOutputs.Count == 0)
        {
            Console.WriteLine("No Valid Target Indices Provided.");
            return 1;
        }

        using CancellationTokenSource appCts = new();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            appCts.Cancel();
        };

        await engine.StartAsync(defaultDevice.EndpointId, selectedOutputs, BufferProfile.Balanced, appCts.Token);
        Console.WriteLine("Mirroring Active. Commands: 's' (Status), 'v <idx> <0-100>', 'd <idx> <0-500>', 'm <idx>', 'q' (Quit)");

        while (!appCts.IsCancellationRequested)
        {
            string? line = Console.ReadLine();
            if (line is null)
            {
                break;
            }

            string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0)
            {
                continue;
            }

            if (string.Equals(parts[0], "q", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            if (string.Equals(parts[0], "s", StringComparison.OrdinalIgnoreCase))
            {
                IReadOnlyList<OutputMeterSnapshot> snapshots = engine.GetMeterSnapshots();
                for (int i = 0; i < snapshots.Count; i++)
                {
                    OutputMeterSnapshot snap = snapshots[i];
                    Console.WriteLine(
                        $"  [{i}] Peak={snap.PeakLevel:F2} Connected={snap.IsConnected} Reconnecting={snap.IsReconnecting} Fill={snap.BufferFillRatio:F2}x Drift={snap.DriftPpm:+0.0;-0.0;0.0}ppm");
                }

                continue;
            }

            if (parts.Length >= 2 && int.TryParse(parts[1], out int targetIdx) && targetIdx >= 0 && targetIdx < selectedOutputs.Count)
            {
                OutputBranchConfig cfg = selectedOutputs[targetIdx];
                if (string.Equals(parts[0], "m", StringComparison.OrdinalIgnoreCase))
                {
                    cfg.Muted = !cfg.Muted;
                    Console.WriteLine($"  Target [{targetIdx}] Muted = {cfg.Muted}");
                }
                else if (string.Equals(parts[0], "v", StringComparison.OrdinalIgnoreCase) && parts.Length >= 3 && int.TryParse(parts[2], out int vol))
                {
                    cfg.Volume = Math.Clamp(vol, 0, 100) / 100.0f;
                    Console.WriteLine($"  Target [{targetIdx}] Volume = {Math.Round(cfg.Volume * 100)}%");
                }
                else if (string.Equals(parts[0], "d", StringComparison.OrdinalIgnoreCase) && parts.Length >= 3 && int.TryParse(parts[2], out int delayMs))
                {
                    cfg.DelayMs = Math.Clamp(delayMs, 0, 500);
                    Console.WriteLine($"  Target [{targetIdx}] Delay = {cfg.DelayMs} ms");
                }
            }
        }

        await engine.StopAsync(CancellationToken.None);
        return 0;
    }
}
