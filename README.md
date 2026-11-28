# SoundFork

SoundFork is a Windows 10/11 (x64) multi-output audio mirroring utility. It captures audio from a single source endpoint and mirrors it simultaneously to two or more physical output devices (built-in speakers, wired, USB, HDMI, and Bluetooth) with per-device resampling, drift correction, delay (`0–500 ms`), volume, and mute.

## Current Status: Phase 1 (Mirroring Engine + Console Harness)

Phase 1 implements the core audio mirroring engine (`SoundFork.Core`), the WASAPI device/capture/render layer (`SoundFork.Devices`), and an interactive console test harness (`SoundFork.Cli`).

> **Important Phase 1 Note:** In Phase 1, SoundFork loopback-captures the current Windows default output device and mirrors it to other selected devices. **The default (source) device itself cannot be delayed by the app**—it plays directly through Windows at its native latency, while mirrored target devices can be delayed (`0–500 ms`).

## Prerequisites & Isolated Toolchain

- Windows 10 (1703+) or Windows 11 (x64)
- Local `.NET 10 SDK` installed in `.dotnet/` (isolated from system-wide SDKs) and local NuGet cache in `.nuget/packages/`

## Build & Run (Phase 1)

```powershell
$env:DOTNET_ROOT = "$PWD\.dotnet"
$env:PATH = "$PWD\.dotnet;$env:PATH"

# Build all projects (warnings treated as errors)
dotnet build SoundFork.sln -c Release -p:Platform=x64

# Run unit tests
dotnet test SoundFork.sln -c Release -p:Platform=x64 --no-build

# Run the Phase 1 console test harness
dotnet run --project src/SoundFork.Cli/SoundFork.Cli.csproj -c Release -p:Platform=x64
```

### Console Commands
Once mirroring is active in `SoundFork.Cli`:
- `s` — print live peak level, connection state, buffer fill ratio, and drift (ppm) per target
- `v <idx> <0-100>` — set target volume percentage
- `d <idx> <0-500>` — set target delay in milliseconds (`0–500 ms`)
- `m <idx>` — toggle mute on target
- `q` — stop mirroring and exit

## Verification & Manual Hardware Test Checklist

### Automated Verification (Verified Locally)
- Lock-free SPSC ring buffer wrap-around, overrun, and underrun accounting (`SpscFloatRingBufferTests`)
- PCM 16-bit / float sample conversion and mono↔stereo channel remapping (`SampleFormatConverterTests`)
- 44.1 kHz → 48 kHz cubic resampling continuity and PI drift controller convergence under ±200 ppm clock skew (`CubicResamplerAndDriftTests`)
- `0–500 ms` delay line timing and clamping (`DelayLineTests`)
- Feedback-loop rejection, single-application master volume, and per-device fault isolation (`MirroringEngineTests`)
- Transport classification and Bluetooth HFP hands-free warning detection (`WasapiDeviceClassifierTests`)

### Manual Real-Hardware Checklist (User Testing)
- [ ] Mirror Windows default playback to 1+ other output devices (built-in, wired/USB, HDMI, Bluetooth)
- [ ] Verify Windows master volume/mute on the default device scales mirrored outputs without double-attenuation
- [ ] Test per-device `v`, `m`, and `d` (`0–500 ms`) commands in `SoundFork.Cli`
- [ ] Test 44.1 kHz and 48 kHz mixed output devices simultaneously with no clicks or growing delay
- [ ] Disconnect and reconnect a target device during playback and verify automatic recovery without restarting
