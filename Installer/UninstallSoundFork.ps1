param(
    [string]$InstallDir = "$env:LOCALAPPDATA\Programs\SoundFork",
    [switch]$UninstallDriver
)

$ErrorActionPreference = "Stop"

Stop-Process -Name "SoundFork.App" -Force -ErrorAction SilentlyContinue

if ($UninstallDriver) {
    Write-Host "Requesting Elevation To Remove SoundFork Speaker Driver..."
    Start-Process -FilePath "pnputil.exe" -ArgumentList "/delete-driver `"SoundForkSpeaker.inf`" /uninstall /force" -Verb RunAs -Wait
}

# Remove HKCU Run Entry If Enabled
$RunKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if (Test-Path $RunKey) {
    Remove-ItemProperty -Path $RunKey -Name "SoundFork" -ErrorAction SilentlyContinue
}

# Remove Start Menu Shortcut
$ShortcutPath = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\SoundFork.lnk"
if (Test-Path $ShortcutPath) {
    Remove-Item $ShortcutPath -Force
}

if (Test-Path $InstallDir) {
    Remove-Item $InstallDir -Recurse -Force
}

Write-Host "SoundFork Uninstalled Cleanly."
