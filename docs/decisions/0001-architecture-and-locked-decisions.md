# ADR-0001: Architecture, Tech Stack, and Locked Decisions

- **Status:** Accepted
- **Date:** 2026-11-28

## Context
SoundFork mirrors Windows system audio from a single virtual speaker endpoint to two or more physical output devices simultaneously across mixed hardware (built-in, wired, USB, HDMI, and multiple Bluetooth devices).

## Decisions
1. **Tech Stack:** C# on .NET 10 (LTS) with WinUI 3 (Windows App SDK 2.7.0) for the desktop UI, WASAPI event-driven shared mode for audio, and C++/WDK (`sysvad`-based) for the Phase 3 virtual speaker driver.
2. **Layer Separation:** `SoundFork.Core` defines capture/render interfaces and owns engine orchestration (DSP, buffering, drift, fault isolation, reconnect) with zero references to other SoundFork projects; `SoundFork.Devices` references `SoundFork.Core` and implements WASAPI capture/render and device lifecycle; `SoundFork.App` uses strict MVVM over interfaces; `SoundFork.Cli` hosts Phase 1 testing.
3. **Per-Device Delay Range:** `0–500 ms` across both the main window and Sync Devices dialog (delaying faster devices to match the slowest).
4. **Default Output Action:** Uses only the public `ms-settings:sound` URI with short inline instructions; undocumented `IPolicyConfig` COM interfaces are not used.
5. **Virtual Device Boundary:** `IVirtualDeviceProvider` isolates the capture source so Phase 2 (user-installed VB-CABLE) swaps cleanly to Phase 3 (SoundFork Speaker driver).
