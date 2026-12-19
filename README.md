# SoundFork

SoundFork Is A Windows 10/11 (x64) Multi-Output Audio Mirroring Utility. It Captures Audio From A Virtual Speaker Endpoint And Mirrors It Simultaneously To Two Or More Physical Output Devices (Built-In Speakers, Wired, USB, HDMI, And Bluetooth) With Per-Device Resampling, Drift Correction, Delay (`0–500 ms`), Volume, Mute, And Acoustic Mic Calibration.

## Architecture
- `Src/SoundFork.Core` — Pure Audio Engine: Lock-Free SPSC Ring Buffers, Format/Channel Conversion, Catmull-Rom Cubic Resampling, Critically-Damped PI Drift Controller, `0–500 ms` Delay Line, Peak Metering, Fault Isolation, Calibration Click Generator, And Cross-Correlation Chirp Analyzer.
- `Src/SoundFork.Devices` — Direct WASAPI COM Interop (`IAudioClient` Event-Driven Loopback & Render), `IMMNotificationClient`, Bluetooth A2DP/HFP Detection, Acoustic Mic Latency Calibration, `IVirtualDeviceProvider` (`SoundForkDriverProvider` + `VbCableVirtualDeviceProvider`), And UAC `DriverInstaller`.
- `Src/SoundFork.App` — Native WinUI 3 (Windows App SDK `2.7.0`) Desktop App With Mica Backdrop, Dark/Light/System Themes, Custom Brand Icon, System Tray (`H.NotifyIcon.WinUI`), Presets, Sync Calibration Dialog With Auto-Estimate & Measure With Mic, And Settings.
- `Src/SoundFork.Cli` — Phase 1 Console Test Harness.
- `Src/SoundFork.Driver` — Phase 3 C++ WDK Render-Only Virtual Speaker Driver (`SoundFork Speaker`, Derived From Microsoft `sysvad`, Ms-PL).

## Build & Test

```powershell
$env:DOTNET_ROOT = "$PWD\.dotnet"
$env:PATH = "$PWD\.dotnet;$env:PATH"

# Build All Managed Projects (Warnings Treated As Errors)
dotnet build SoundFork.sln -c Release -p:Platform=x64

# Run Unit Tests
dotnet test SoundFork.sln -c Release -p:Platform=x64 --no-build

# Run The WinUI 3 Desktop App
dotnet run --project Src/SoundFork.App/SoundFork.App.csproj -c Release -p:Platform=x64
```

## Phase 3 & Phase 4 Documentation
- **VM Driver Build & Test-Signing:** [Docs/Phase3VmDriverTesting.md](Docs/Phase3VmDriverTesting.md) *(Never Run `testsigning` On Your Main PC)*
- **Driver Signing & Public Distribution Guide:** [Docs/DriverSigningGuide.md](Docs/DriverSigningGuide.md) *(Partner Center, EV Cert, Attestation Vs. WHCP/HLK)*
- **Release Packaging:** Run `.\Installer\PackageRelease.ps1` To Publish A Self-Contained `win-x64` Bundle (`dist\SoundFork-win-x64.zip`) With `InstallSoundFork.ps1` And `UninstallSoundFork.ps1`.

## Verification Summary

### Verified Locally (Automated)
- `SoundFork.Core.Tests` (**24/24** Passing): SPSC Ring Buffer & Frame Discard, Sample/Channel Conversion, 44.1→48 kHz Cubic Resampling, ±200–1500 ppm Drift Convergence, `0–500 ms` Delay Line, Transport-Aware Latency Compensation, Auto-Estimate Selection Rules, Acoustic Chirp Cross-Correlation, Feedback-Loop Guard, Master Volume Scaling, Per-Device Fault Isolation, Backlog Snap Recovery, And Calibration Test-Click Generation.
- `SoundFork.Devices.Tests` (**5/5** Passing): Transport Classification, Bluetooth HFP Mono Detection, 1-Byte-Packed `WAVEFORMATEXTENSIBLE` Parsing, VB-CABLE Detection, And `SoundFork Speaker` Provider Priority.

### Real-Hardware & VM Test Notes
- **Phase 1 & Phase 2** Verified On Real Hardware (Dual Output Mirroring, Live `0–500 ms` Delay + Auto-Estimate + Acoustic Mic Calibration).
- **Bluetooth Adapter Limit (Acceptance Test 2):** On Some Single-Radio PC Bluetooth Adapters, Windows (`BthA2dp.sys`) May Reject A Second Concurrent Bluetooth A2DP Stereo Stream With `0x88890008` (`AUDCLNT_E_UNSUPPORTED_FORMAT`). SoundFork Isolates Any Faulted Output So Remaining Outputs Continue Playing.
- **Phase 3 Driver (`SoundFork.Driver`):** Requires WDK (`portcls.h`) And VM Test-Signing Per [Docs/Phase3VmDriverTesting.md](Docs/Phase3VmDriverTesting.md) (Not Compiled On A WDK-Less Host).
