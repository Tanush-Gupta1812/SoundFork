# SoundFork Engineering Standards

All Rules Use **MUST** / **MUST NOT** And Apply To Every Change In This Repository.

## 1. Architecture
- `SoundFork.Core` MUST Define The Capture And Render Interfaces And Own Engine Orchestration (Audio Pipelines, Ring Buffers, Resampling, Drift Control, Delay, Volume/Mute, Metering, Per-Device Fault Isolation, Acoustic Analysis, And Reconnect Logic), And MUST NOT Reference Any Other SoundFork Project.
- `SoundFork.Devices` MUST Implement `SoundFork.Core` Capture/Render/Calibration Interfaces Using WASAPI, Own `IMMNotificationClient`, `IVirtualDeviceProvider`, And Bluetooth Profile Detection, And MAY Reference `SoundFork.Core` Only (Never `SoundFork.App`).
- `SoundFork.App` MUST Use WinUI 3 With MVVM; Views And Code-Behind MUST NOT Contain Business Or Audio Logic.
- `SoundFork.Cli` MUST Only Host The Phase 1 Console Harness Over `Core` And `Devices`.
- Cross-Layer Boundaries MUST Use Interfaces And Dependency Injection.
- Major Architectural Decisions MUST Be Recorded In `Docs/Decisions/`.

## 2. File, Folder, & Text Casing Conventions
- All Project Folders And Source/Script/Documentation Files (`Src/`, `Tests/`, `Docs/`, `Installer/`, And Files Inside `.agents/rules/`) MUST Use `PascalCase` Naming (Except Tool-Mandated Dotfiles And Root Repository Files Such As `.editorconfig`, `.gitignore`, `global.json`, `AGENTS.md`, `README.md`, `LICENSE`).
- All User-Facing UI Labels, Notifications, Error Messages, Log Templates, Console Prompts, Markdown Content, And Commit Messages MUST Use `Title Case` Formatting (Preserving Exact Code Identifiers, Paths, Flags, And Units Such As `ms`, `kHz`, `ppm`).

## 3. C# Standards
- Projects MUST Enable `<Nullable>enable</Nullable>` And `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
- Each `.cs` File MUST Contain At Most One Public Type (Nested Types Excluded).
- Public Types And Members MUST Use `PascalCase`; Private Fields MUST Use `_camelCase`; Constants MUST Use `PascalCase`.
- Async Methods MUST Accept `CancellationToken` Where Cancellable, Use `Async` Suffixes, And MUST NOT Block With `.Result` Or `.Wait()`.
- COM Objects, WASAPI Clients, Wait Handles, And Unmanaged Audio Buffers MUST Be Wrapped In `IDisposable` Safe Wrappers With Clear Single Ownership And Deterministic Disposal.

## 4. Real-Time Audio Threads
- Capture And Render Callback Threads MUST NOT Allocate On The Managed Heap (`new`, LINQ, Boxing, Closures, String Formatting).
- Audio Threads MUST NOT Acquire Locks (`lock`, `Monitor`, `Mutex`, `SemaphoreSlim`). Use Lock-Free SPSC Ring Buffers And Atomic Operations (`Volatile` / `Interlocked`).
- Audio Threads MUST NOT Perform Blocking I/O, Sleep, Or Write Logs; Waiting On The WASAPI Buffer Event Is The Only Permitted Wait.
- No Exception May Escape An Audio Thread: Catch At The Thread Boundary, Signal A Control Thread Without Allocating Or Logging On The Audio Thread, And Let The Control Thread Log And Recover.

## 5. Errors & Logging
- Exceptions MUST NOT Be Swallowed Silently (`catch { }`); Catch Specific Exceptions, Handle Or Propagate Them, And Log Context.
- The App MUST Use A Single Structured Logging Approach (`Microsoft.Extensions.Logging` To Local Rolling Files).
- Logs MUST NOT Contain Personal Data, Credentials, Or User File Paths Beyond Sanitized App-Relative/Device-Friendly Diagnostics.

## 6. Testing
- Every Logic Change And Bug Fix MUST Include Automated Unit Tests In The Test Project Matching The Code (e.g., `Tests/SoundFork.Core.Tests`, `Tests/SoundFork.Devices.Tests`).
- Hardware-Dependent Behaviour MUST Be Documented In The Manual Test Checklist.
- `dotnet build` And `dotnet test` MUST Pass With Zero Warnings Before Any Task Is Marked Done.

## 7. Workflow
- Work MUST Stay Strictly Within The Currently Approved Phase; Stop After Each Phase For User Hardware Testing.
- Changes MUST Be Small And Focused; MUST NOT Perform Unrelated Refactoring.
- MUST Ask The User Before Changing Architecture, Public Boundaries, Or Locked Decisions.

## 8. Dependencies
- MUST Ask The User Before Adding Any NuGet Package Or External Dependency, Stating Its License And Why It Is Needed.
- Auxiliary Scripts, Automation, Or Tools (e.g., Python/Node) MUST Use A Project-Local Isolated Environment (`.venv` Or Local `node_modules`) And MUST NOT Install Packages Or Alter The Global System Environment.

## 9. Git
- Commits MUST Be Small And Use Conventional Commits (`feat:`, `fix:`, `docs:`, `test:`, `chore:`, `refactor:`) With Title Case Summaries.
- MUST NOT Run `git commit` Or `git push` Without Explicit User Approval.

## 10. Security & Host Safety
- This Is A Public Repository: MUST NOT Commit Secrets, Certificates (`*.pfx`, `*.p12`, `*.pvk`, `*.key`, `*.cer`, `*.snk`), `.env` Files, Or Third-Party Binaries (e.g., VB-CABLE).
- MUST NOT Run `bcdedit`, Enable Test Signing, Or Install/Uninstall Drivers On The User's Main PC.
- The Desktop App MUST Run Without Administrator Rights; UAC Elevation MUST Be Requested Only For Driver Install/Uninstall.
- App Runtime MUST Remain Fully Offline With Zero Telemetry.

## 11. Reporting
- Final Summaries MUST Separate What Was Verified Locally (Builds, Unit Tests) From What Requires Real-Hardware Or VM Testing.
- MUST NOT Claim Untested Behavior Works.

## 12. Driver (Phase 3)
- `Src/SoundFork.Driver` MUST Be Isolated From Managed Projects, Written In C++ With The WDK (`portcls` / WaveRT), And Compile With `/W4 /WX` (Warnings As Errors).
- Microsoft `sysvad`-Derived Code MUST Retain Its Original MS-PL License And Copyright Notices.
