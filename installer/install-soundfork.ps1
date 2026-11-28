param(
    [string]$InstallDir = "$env:LOCALAPPDATA\Programs\SoundFork",
    [switch]$InstallDriver
)

$ErrorActionPreference = "Stop"
$SourceDir = $PSScriptRoot

Write-Host "Installing SoundFork to $InstallDir..."
New-Item -ItemType Directory -Force $InstallDir | Out-Null
Copy-Item "$SourceDir\*" $InstallDir -Recurse -Force -Exclude "install-soundfork.ps1"

# Create Start Menu shortcut (per-user, no elevation needed)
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
        throw "Driver INF not found at $InfPath. Build and sign SoundFork.Driver first."
    }

    Write-Host "Requesting elevation to install SoundFork Speaker driver..."
    Start-Process -FilePath "pnputil.exe" -ArgumentList "/add-driver `"$InfPath`" /install" -Verb RunAs -Wait
}

Write-Host "SoundFork installed successfully."
