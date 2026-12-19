# ADR-0001: Architecture, Tech Stack, And Locked Decisions

- **Status:** Accepted
- **Date:** 2026-11-28

## Context
SoundFork Mirrors Windows System Audio From A Single Virtual Speaker Endpoint To Two Or More Physical Output Devices Simultaneously Across Mixed Hardware (Built-In, Wired, USB, HDMI, And Multiple Bluetooth Devices).

## Decisions
1. **Tech Stack:** C# On .NET 10 (LTS) With WinUI 3 (Windows App SDK 2.7.0) For The Desktop UI, WASAPI Event-Driven Shared Mode For Audio, And C++/WDK (`sysvad`-Based) For The Phase 3 Virtual Speaker Driver.
2. **Layer Separation:** `SoundFork.Core` Defines Capture/Render Interfaces And Owns Engine Orchestration (DSP, Buffering, Drift, Fault Isolation, Reconnect) With Zero References To Other SoundFork Projects; `SoundFork.Devices` References `SoundFork.Core` And Implements WASAPI Capture/Render And Device Lifecycle; `SoundFork.App` Uses Strict MVVM Over Interfaces; `SoundFork.Cli` Hosts Phase 1 Testing.
3. **Per-Device Delay Range:** `0–500 ms` Across Both The Main Window And Sync Devices Dialog (Delaying Faster Devices To Match The Slowest).
4. **Default Output Action:** Uses Only The Public `ms-settings:sound` URI With Short Inline Instructions; Undocumented `IPolicyConfig` COM Interfaces Are Not Used.
5. **Virtual Device Boundary:** `IVirtualDeviceProvider` Isolates The Capture Source So Phase 2 (User-Installed VB-CABLE) Swaps Cleanly To Phase 3 (SoundFork Speaker Driver).
