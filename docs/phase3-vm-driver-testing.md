# Phase 3: Building & Test-Signing `SoundFork Speaker` in a VM

> **SECURITY WARNING — READ BEFORE RUNNING ANY COMMANDS:**
> - **NEVER** enable `testsigning` (`bcdedit /set testsigning on`) or install unsigned/test-signed kernel drivers on your **main PC**. Enabling test signing weakens Windows kernel Driver Signature Enforcement (DSE) and allows any test-signed kernel driver to load.
> - Perform **all** steps below exclusively inside an isolated **Windows 10/11 x64 Virtual Machine** (e.g., Hyper-V, VMware, or VirtualBox) with a snapshot taken beforehand.

---

## 1. VM Prerequisites
1. Create a Windows 10/11 x64 VM and take a clean snapshot.
2. Inside the VM, install:
   - **Visual Studio 2022** with **Desktop development with C++**
   - **Windows SDK** and **Windows Driver Kit (WDK)** matching your Windows SDK version
   - **WDK Visual Studio extension** (installed automatically by the WDK installer)

## 2. Build `SoundFork.Driver` (Inside the VM)
Open **Developer Command Prompt for VS 2022** (x64) in the repository root and run:

```cmd
msbuild src\SoundFork.Driver\SoundFork.Driver.sln /p:Configuration=Release /p:Platform=x64
```

This compiles `SoundForkSpeaker.sys` with `/W4 /WX` (warnings as errors) and packages `SoundForkSpeaker.inf` into `src\SoundFork.Driver\x64\Release\`.

## 3. Create a Local Test Certificate & Sign (Inside the VM Only)
> **Public Repo Rule:** Never store or commit `.pfx`, `.cer`, or `.pvk` files inside the repository. Keep them in a temporary folder outside the repo (e.g., `C:\Temp\TestCert\`).

In an **elevated PowerShell** inside the VM:

```powershell
New-Item -ItemType Directory -Force C:\Temp\TestCert | Out-Null
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=SoundFork Test Cert" -CertStoreLocation "Cert:\LocalMachine\My"
Export-Certificate -Cert $cert -FilePath C:\Temp\TestCert\SoundForkTest.cer
Import-Certificate -FilePath C:\Temp\TestCert\SoundForkTest.cer -CertStoreLocation "Cert:\LocalMachine\Root"
Import-Certificate -FilePath C:\Temp\TestCert\SoundForkTest.cer -CertStoreLocation "Cert:\LocalMachine\TrustedPublisher"
```

Sign the driver binary and generate/sign the catalog file (from **Developer Command Prompt for VS 2022**):

```cmd
set OUTDIR=src\SoundFork.Driver\x64\Release\SoundFork.Driver
inf2cat /driver:%OUTDIR% /os:10_X64
signtool sign /v /fd SHA256 /s My /n "SoundFork Test Cert" %OUTDIR%\SoundForkSpeaker.sys
signtool sign /v /fd SHA256 /s My /n "SoundFork Test Cert" %OUTDIR%\SoundForkSpeaker.cat
```

## 4. Enable Test Signing & Install Driver (Inside the VM Only)

> **BOOT/SECURITY WARNING:** The `bcdedit` command below modifies Windows Boot Configuration Data to allow test-signed kernel drivers. **Run this ONLY inside your VM, never on your host PC.**

In an **elevated Command Prompt** inside the VM:

```cmd
bcdedit /set testsigning on
shutdown /r /t 0
```

After the VM reboots (you will see "Test Mode" in the bottom-right corner), install the root-enumerated virtual speaker using `devcon.exe` (included in the WDK `Tools\x64` folder):

```cmd
devcon install src\SoundFork.Driver\x64\Release\SoundFork.Driver\SoundForkSpeaker.inf Root\SoundForkSpeaker
```

## 5. Verify in Windows & SoundFork
1. Open **Windows Sound settings** (`ms-settings:sound`) in the VM—confirm **`SoundFork Speaker`** appears under Output devices.
2. Launch `SoundFork.App` and confirm it detects **`SoundFork Speaker`** automatically.
3. To revert test signing in the VM when done:
   ```cmd
   bcdedit /set testsigning off
   ```
