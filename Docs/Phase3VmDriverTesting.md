# Phase 3: Building & Test-Signing `SoundFork Speaker` In A VM

> **SECURITY WARNING — READ BEFORE RUNNING ANY COMMANDS:**
> - **NEVER** Enable `testsigning` (`bcdedit /set testsigning on`) Or Install Unsigned/Test-Signed Kernel Drivers On Your **Main PC**. Enabling Test Signing Weakens Windows Kernel Driver Signature Enforcement (DSE) And Allows Any Test-Signed Kernel Driver To Load.
> - Perform **All** Steps Below Exclusively Inside An Isolated **Windows 10/11 x64 Virtual Machine** (e.g., Hyper-V, VMware, Or VirtualBox) With A Snapshot Taken Beforehand.

---

## 1. VM Prerequisites
1. Create A Windows 10/11 x64 VM And Take A Clean Snapshot.
2. Inside The VM, Install:
   - **Visual Studio 2022** With **Desktop Development With C++**
   - **Windows SDK** And **Windows Driver Kit (WDK)** Matching Your Windows SDK Version
   - **WDK Visual Studio Extension** (Installed Automatically By The WDK Installer)

## 2. Build `SoundFork.Driver` (Inside The VM)
Open **Developer Command Prompt For VS 2022** (x64) In The Repository Root And Run:

```cmd
msbuild Src\SoundFork.Driver\SoundFork.Driver.sln /p:Configuration=Release /p:Platform=x64
```

This Compiles `SoundForkSpeaker.sys` With `/W4 /WX` (Warnings As Errors) And Packages `SoundForkSpeaker.inf` Into `Src\SoundFork.Driver\x64\Release\`.

## 3. Create A Local Test Certificate & Sign (Inside The VM Only)
> **Public Repo Rule:** Never Store Or Commit `.pfx`, `.cer`, Or `.pvk` Files Inside The Repository. Keep Them In A Temporary Folder Outside The Repo (e.g., `C:\Temp\TestCert\`).

In An **Elevated PowerShell** Inside The VM:

```powershell
New-Item -ItemType Directory -Force C:\Temp\TestCert | Out-Null
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=SoundFork Test Cert" -CertStoreLocation "Cert:\LocalMachine\My"
Export-Certificate -Cert $cert -FilePath C:\Temp\TestCert\SoundForkTest.cer
Import-Certificate -FilePath C:\Temp\TestCert\SoundForkTest.cer -CertStoreLocation "Cert:\LocalMachine\Root"
Import-Certificate -FilePath C:\Temp\TestCert\SoundForkTest.cer -CertStoreLocation "Cert:\LocalMachine\TrustedPublisher"
```

Sign The Driver Binary And Generate/Sign The Catalog File (From **Developer Command Prompt For VS 2022**):

```cmd
set OUTDIR=Src\SoundFork.Driver\x64\Release\SoundFork.Driver
inf2cat /driver:%OUTDIR% /os:10_X64
signtool sign /v /fd SHA256 /s My /n "SoundFork Test Cert" %OUTDIR%\SoundForkSpeaker.sys
signtool sign /v /fd SHA256 /s My /n "SoundFork Test Cert" %OUTDIR%\SoundForkSpeaker.cat
```

## 4. Enable Test Signing & Install Driver (Inside The VM Only)

> **BOOT/SECURITY WARNING:** The `bcdedit` Command Below Modifies Windows Boot Configuration Data To Allow Test-Signed Kernel Drivers. **Run This ONLY Inside Your VM, Never On Your Host PC.**

In An **Elevated Command Prompt** Inside The VM:

```cmd
bcdedit /set testsigning on
shutdown /r /t 0
```

After The VM Reboots (You Will See "Test Mode" In The Bottom-Right Corner), Install The Root-Enumerated Virtual Speaker Using `devcon.exe` (Included In The WDK `Tools\x64` Folder):

```cmd
devcon install Src\SoundFork.Driver\x64\Release\SoundFork.Driver\SoundForkSpeaker.inf Root\SoundForkSpeaker
```

## 5. Verify In Windows & SoundFork
1. Open **Windows Sound Settings** (`ms-settings:sound`) In The VM—Confirm **`SoundFork Speaker`** Appears Under Output Devices.
2. Launch `SoundFork.App` And Confirm It Detects **`SoundFork Speaker`** Automatically.
3. To Revert Test Signing In The VM When Done:
   ```cmd
   bcdedit /set testsigning off
   ```
