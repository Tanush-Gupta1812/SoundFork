---
trigger: always_on
---

# SoundFork Engineering Standards

All rules use **MUST** / **MUST NOT** and apply to every change in this repository.

## 1. Architecture
- `SoundFork.Core` MUST define the capture and render interfaces and own engine orchestration (audio pipelines, ring buffers, resampling, drift control, delay, volume/mute, metering, per-device fault isolation, and reconnect logic), and MUST NOT reference any other SoundFork project.
- `SoundFork.Devices` MUST implement `SoundFork.Core` capture/render interfaces using WASAPI, own `IMMNotificationClient`, `IVirtualDeviceProvider`, and Bluetooth profile detection, and MAY reference `SoundFork.Core` only (never `SoundFork.App`).
- `SoundFork.App` MUST use WinUI 3 with MVVM; views and code-behind MUST NOT contain business or audio logic.
- `SoundFork.Cli` MUST only host the Phase 1 console harness over `Core` and `Devices`.
- Cross-layer boundaries MUST use interfaces and dependency injection.
- Major architectural decisions MUST be recorded in `docs/decisions/`.

## 2. C# Standards
- Projects MUST enable `<Nullable>enable</Nullable>` and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
- Each `.cs` file MUST contain at most one public type (nested types excluded).
- Public types and members MUST use `PascalCase`; private fields MUST use `_camelCase`; constants MUST use `PascalCase`.
- Async methods MUST accept `CancellationToken` where cancellable, use `Async` suffixes, and MUST NOT block with `.Result` or `.Wait()`.
- COM objects, WASAPI clients, wait handles, and unmanaged audio buffers MUST be wrapped in `IDisposable` safe wrappers with clear single ownership and deterministic disposal.

## 3. Real-Time Audio Threads
- Capture and render callback threads MUST NOT allocate on the managed heap (`new`, LINQ, boxing, closures, string formatting).
- Audio threads MUST NOT acquire locks (`lock`, `Monitor`, `Mutex`, `SemaphoreSlim`). Use lock-free SPSC ring buffers and atomic operations (`Volatile` / `Interlocked`).
- Audio threads MUST NOT perform blocking I/O, sleep, or write logs; waiting on the WASAPI buffer event is the only permitted wait.
- No exception may escape an audio thread: catch at the thread boundary, signal a control thread without allocating or logging on the audio thread, and let the control thread log and recover.

## 4. Errors & Logging
- Exceptions MUST NOT be swallowed silently (`catch { }`); catch specific exceptions, handle or propagate them, and log context.
- The app MUST use a single structured logging approach (`Microsoft.Extensions.Logging` to local rolling files).
- Logs MUST NOT contain personal data, credentials, or user file paths beyond sanitized app-relative/device-friendly diagnostics.

## 5. Testing
- Every logic change and bug fix MUST include automated unit tests in the test project matching the code (e.g., `tests/SoundFork.Core.Tests`, `tests/SoundFork.Devices.Tests`).
- Hardware-dependent behaviour MUST be documented in the manual test checklist.
- `dotnet build` and `dotnet test` MUST pass with zero warnings before any task is marked done.

## 6. Workflow
- Work MUST stay strictly within the currently approved phase; stop after each phase for user hardware testing.
- Changes MUST be small and focused; MUST NOT perform unrelated refactoring.
- MUST ask the user before changing architecture, public boundaries, or locked decisions.

## 7. Dependencies
- MUST ask the user before adding any NuGet package or external dependency, stating its license and why it is needed.
- Auxiliary scripts, automation, or tools (e.g., Python/Node) MUST use a project-local isolated environment (`.venv` or local `node_modules`) and MUST NOT install packages or alter the global system environment.

## 8. Git
- Commits MUST be small and use Conventional Commits (`feat:`, `fix:`, `docs:`, `test:`, `chore:`, `refactor:`).
- MUST NOT run `git commit` or `git push` without explicit user approval.

## 9. Security & Host Safety
- This is a public repository: MUST NOT commit secrets, certificates (`*.pfx`, `*.p12`, `*.pvk`, `*.key`, `*.cer`, `*.snk`), `.env` files, or third-party binaries (e.g., VB-CABLE).
- MUST NOT run `bcdedit`, enable test signing, or install/uninstall drivers on the user's main PC.
- The desktop app MUST run without administrator rights; UAC elevation MUST be requested only for driver install/uninstall.
- App runtime MUST remain fully offline with zero telemetry.

## 10. Reporting
- Final summaries MUST separate what was verified locally (builds, unit tests) from what requires real-hardware or VM testing.
- MUST NOT claim untested behavior works.

## 11. Driver (Phase 3)
- `src/SoundFork.Driver` MUST be isolated from managed projects, written in C++ with the WDK (`portcls` / WaveRT), and compile with `/W4 /WX` (warnings as errors).
- Microsoft `sysvad`-derived code MUST retain its original MS-PL license and copyright notices.
