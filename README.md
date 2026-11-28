# SoundFork

SoundFork is a Windows 10/11 (x64) multi-output audio mirroring utility. It captures audio from a virtual speaker endpoint and mirrors it simultaneously to two or more physical output devices (built-in speakers, wired, USB, HDMI, and Bluetooth) with per-device resampling, drift correction, delay (`0–500 ms`), volume, and mute.

## Architecture
- `src/SoundFork.Core` — Pure audio engine: lock-free SPSC ring buffers, format/channel conversion, Catmull-Rom cubic resampling, PI drift controller, `0–500 ms` delay line, peak metering, fault isolation, and calibration click generator.
- `src/SoundFork.Devices` — Direct WASAPI COM interop (`IAudioClient` event-driven loopback & render), `IMMNotificationClient`, Bluetooth A2DP/HFP detection, `IVirtualDeviceProvider` (`SoundForkDriverProvider` + `VbCableVirtualDeviceProvider`), and UAC `DriverInstaller`.
- `src/SoundFork.App` — Native WinUI 3 (Windows App SDK `2.7.0`) desktop app with Mica backdrop, Dark/Light themes, system tray (`H.NotifyIcon.WinUI`), presets, Sync calibration dialog, and Settings.
- `src/SoundFork.Cli` — Phase 1 console test harness.
- `src/SoundFork.Driver` — Phase 3 C++ WDK render-only virtual speaker driver (`SoundFork Speaker`, derived from Microsoft `sysvad`, Ms-PL).

## Build & Test

```powershell
$env:DOTNET_ROOT = "$PWD\.dotnet"
$env:PATH = "$PWD\.dotnet;$env:PATH"

# Build all managed projects (warnings treated as errors)
dotnet build SoundFork.sln -c Release -p:Platform=x64

# Run unit tests
dotnet test SoundFork.sln -c Release -p:Platform=x64 --no-build

# Run the WinUI 3 Desktop App
dotnet run --project src/SoundFork.App/SoundFork.App.csproj -c Release -p:Platform=x64
```

## Phase 3 & Phase 4 Documentation
- **VM Driver Build & Test-Signing:** [docs/phase3-vm-driver-testing.md](docs/phase3-vm-driver-testing.md) *(never run `testsigning` on your main PC)*
- **Driver Signing & Public Distribution Guide:** [docs/driver-signing-guide.md](docs/driver-signing-guide.md) *(Partner Center, EV cert, Attestation vs. WHCP/HLK)*
- **Release Packaging:** Run `.\installer\package-release.ps1` to publish a self-contained `win-x64` bundle (`dist\SoundFork-win-x64.zip`) with `install-soundfork.ps1` and `uninstall-soundfork.ps1`.

## Verification Summary

### Verified Locally (Automated)
- `SoundFork.Core.Tests` (**13/13** passing): SPSC ring buffer, sample/channel conversion, 44.1→48 kHz cubic resampling, ±200 ppm drift convergence, `0–500 ms` delay line, latency compensation math, feedback-loop guard, master volume scaling, per-device fault isolation, and calibration test-click generation.
- `SoundFork.Devices.Tests` (**5/5** passing): Transport classification, Bluetooth HFP mono detection, 1-byte-packed `WAVEFORMATEXTENSIBLE` parsing, VB-CABLE detection, and `SoundFork Speaker` provider priority.

### Real-Hardware & VM Test Notes
- **Phase 1 & Phase 2** verified on real hardware (laptop speakers + Bluetooth speaker via VB-CABLE, live `0–500 ms` delay + Auto-estimate).
- **Bluetooth Adapter Limit (Acceptance Test 2):** On a standard single-radio PC Bluetooth adapter, Windows (`BthA2dp.sys`) rejects a second concurrent Bluetooth A2DP stereo stream with `0x88890008` (`AUDCLNT_E_UNSUPPORTED_FORMAT`). SoundFork isolates the fault so remaining outputs continue playing; using two Bluetooth speakers simultaneously requires a USB Bluetooth audio transmitter or Windows 11 LE Audio-capable hardware.
- **Phase 3 Driver (`SoundFork.Driver`):** Requires WDK (`portcls.h`) and VM test-signing per [docs/phase3-vm-driver-testing.md](docs/phase3-vm-driver-testing.md) (not compiled on a WDK-less host).
