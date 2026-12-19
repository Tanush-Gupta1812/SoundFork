param(
    [string]$Configuration = "Release",
    [string]$OutputDir = "dist\SoundFork-win-x64"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
Push-Location $RepoRoot

try {
    $env:DOTNET_ROOT = Join-Path $RepoRoot ".dotnet"
    $env:PATH = "$env:DOTNET_ROOT;$env:PATH"

    if (Test-Path $OutputDir) {
        Remove-Item $OutputDir -Recurse -Force
    }

    Write-Host "Publishing SoundFork.App ($Configuration, Win-x64, Self-Contained)..."
    dotnet publish Src\SoundFork.App\SoundFork.App.csproj `
        -c $Configuration `
        -r win-x64 `
        --self-contained true `
        -p:Platform=x64 `
        -o $OutputDir

    if ($LASTEXITCODE -ne 0) {
        throw "Dotnet Publish Failed."
    }

    # Copy Installer/Uninstaller Scripts
    Copy-Item (Join-Path $PSScriptRoot "InstallSoundFork.ps1") $OutputDir -Force
    Copy-Item (Join-Path $PSScriptRoot "UninstallSoundFork.ps1") $OutputDir -Force
    Copy-Item (Join-Path $RepoRoot "THIRD-PARTY-NOTICES.md") $OutputDir -Force
    Copy-Item (Join-Path $RepoRoot "LICENSE") $OutputDir -Force

    # Include Signed Driver Package If Present In Src\SoundFork.Driver\x64\Release\SoundFork.Driver
    $DriverBuildDir = Join-Path $RepoRoot "Src\SoundFork.Driver\x64\$Configuration\SoundFork.Driver"
    if (Test-Path (Join-Path $DriverBuildDir "SoundForkSpeaker.inf")) {
        $TargetDriverDir = Join-Path $OutputDir "driver"
        New-Item -ItemType Directory -Force $TargetDriverDir | Out-Null
        Copy-Item "$DriverBuildDir\*" $TargetDriverDir -Recurse -Force
        Write-Host "Included Driver Package From $DriverBuildDir"
    }
    else {
        Write-Host "Note: Built Driver Package Not Found At $DriverBuildDir; App Packaged Without Driver Binaries."
    }

    $ZipPath = "$OutputDir.zip"
    if (Test-Path $ZipPath) {
        Remove-Item $ZipPath -Force
    }

    Compress-Archive -Path "$OutputDir\*" -DestinationPath $ZipPath
    Write-Host "Release Package Ready: $ZipPath"
}
finally {
    Pop-Location
}
