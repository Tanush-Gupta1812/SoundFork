# SoundFork — Project Overview & Build Commands

SoundFork Is A Windows 10/11 (x64) Desktop Utility That Mirrors System Audio From A Virtual Speaker Endpoint To Two Or More Physical Output Devices Simultaneously.

**Engineering Rules:** All Contributors And Agents Must Follow [.agents/rules/EngineeringStandards.md](.agents/rules/EngineeringStandards.md).

## Repository Layout
```text
.agents/rules/EngineeringStandards.md    # Mandatory Engineering Rules
Docs/Decisions/                          # Architecture Decision Records (ADRs)
Installer/                               # Release Packaging & Install Scripts
Src/
├── SoundFork.Core/                      # Pure Audio Engine, Ring Buffers, Resampling, Drift, Delay, Acoustic Sync
├── SoundFork.Devices/                   # WASAPI Enumeration, Notifications, Mic Calibration, IVirtualDeviceProvider
├── SoundFork.App/                       # WinUI 3 Desktop App (Phase 2)
├── SoundFork.Cli/                       # Console Test Harness (Phase 1)
└── SoundFork.Driver/                    # C++ WDK Virtual Speaker Driver (Phase 3)
Tests/
├── SoundFork.Core.Tests/                # Unit Tests For Audio Engine
└── SoundFork.Devices.Tests/             # Unit Tests For WASAPI & Device Providers
```

## Build & Test Commands
*(Requires .NET 10 SDK x64, Windows App SDK, And Visual Studio 2022 With C++ Desktop + WDK For Phase 3.)*

```powershell
# Restore & Build All .NET Projects
dotnet build SoundFork.sln -c Release -p:Platform=x64

# Run Unit Tests
dotnet test SoundFork.sln -c Release -p:Platform=x64 --no-build

# Run Phase 1 CLI Test Harness
dotnet run --project Src/SoundFork.Cli/SoundFork.Cli.csproj -c Release

# Build Phase 3 Driver (Inside WDK / VS Developer Command Prompt For x64)
msbuild Src/SoundFork.Driver/SoundFork.Driver.sln /p:Configuration=Release /p:Platform=x64
```
