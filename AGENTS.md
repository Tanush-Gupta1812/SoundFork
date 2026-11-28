# SoundFork — Project Overview & Build Commands

SoundFork is a Windows 10/11 (x64) desktop utility that mirrors system audio from a virtual speaker endpoint to two or more physical output devices simultaneously.

**Engineering Rules:** All contributors and agents must follow [.agents/rules/engineering-standards.md](.agents/rules/engineering-standards.md).

## Repository Layout
```text
.agents/rules/engineering-standards.md   # Mandatory engineering rules
docs/decisions/                          # Architecture Decision Records (ADRs)
stitch_twinwave_multi_audio_output_utility/  # UI design system & XAML reference
src/
├── SoundFork.Core/                      # Pure audio engine, ring buffers, resampling, drift, delay
├── SoundFork.Devices/                   # WASAPI enumeration, notifications, IVirtualDeviceProvider
├── SoundFork.App/                       # WinUI 3 desktop app (Phase 2)
├── SoundFork.Cli/                       # Console test harness (Phase 1)
└── SoundFork.Driver/                    # C++ WDK virtual speaker driver (Phase 3)
tests/
└── SoundFork.Core.Tests/                # Unit tests for audio engine
```

## Build & Test Commands
*(Requires .NET 10 SDK x64, Windows App SDK, and Visual Studio 2022 with C++ Desktop + WDK for Phase 3.)*

```powershell
# Restore & build all .NET projects
dotnet build SoundFork.sln -c Release -p:Platform=x64

# Run unit tests
dotnet test tests/SoundFork.Core.Tests/SoundFork.Core.Tests.csproj -c Release

# Run Phase 1 CLI test harness
dotnet run --project src/SoundFork.Cli/SoundFork.Cli.csproj -c Release

# Build Phase 3 Driver (inside WDK / VS Developer Command Prompt for x64)
msbuild src/SoundFork.Driver/SoundFork.Driver.sln /p:Configuration=Release /p:Platform=x64
```
