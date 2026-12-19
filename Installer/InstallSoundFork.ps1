param(
    [string]$InstallDir = "$env:LOCALAPPDATA\Programs\SoundFork",
    [switch]$InstallDriver
)

$ErrorActionPreference = "Stop"
$SourceDir = $PSScriptRoot

Write-Host "Installing SoundFork To $InstallDir..."
New-Item -ItemType Directory -Force $InstallDir | Out-Null
Copy-Item "$SourceDir\*" $InstallDir -Recurse -Force -Exclude "InstallSoundFork.ps1"

# Create Start Menu Shortcut (Per-User, No Elevation Needed)
$StartMenuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
$ShortcutPath = Join-Path $StartMenuDir "SoundFork.lnk"
$WshShell = New-Object -ComObject WScript.Shell
$Shortcut = $WshShell.CreateShortcut($ShortcutPath)
$Shortcut.TargetPath = Join-Path $InstallDir "SoundFork.App.exe"
$Shortcut.WorkingDirectory = $InstallDir
$Shortcut.Description = "SoundFork Multi-Output Audio"
$Shortcut.Save()

if ($InstallDriver) {
    $InfPath = Join-Path $InstallDir "driver\SoundForkSpeaker.inf"
    if (-not (Test-Path $InfPath)) {
        throw "Driver INF Not Found At $InfPath. Build And Sign SoundFork.Driver First."
    }

    Write-Host "Requesting Elevation To Install SoundFork Speaker Driver..."
    Start-Process -FilePath "pnputil.exe" -ArgumentList "/add-driver `"$InfPath`" /install" -Verb RunAs -Wait
}

Write-Host "SoundFork Installed Successfully."
