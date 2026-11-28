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

    Write-Host "Publishing SoundFork.App ($Configuration, win-x64, self-contained)..."
    dotnet publish src\SoundFork.App\SoundFork.App.csproj `
        -c $Configuration `
        -r win-x64 `
        --self-contained true `
        -p:Platform=x64 `
        -o $OutputDir

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed."
    }

    # Copy installer/uninstaller scripts
    Copy-Item (Join-Path $PSScriptRoot "install-soundfork.ps1") $OutputDir -Force
    Copy-Item (Join-Path $PSScriptRoot "uninstall-soundfork.ps1") $OutputDir -Force
    Copy-Item (Join-Path $RepoRoot "THIRD-PARTY-NOTICES.md") $OutputDir -Force
    Copy-Item (Join-Path $RepoRoot "LICENSE") $OutputDir -Force

    # Include signed driver package if present in src\SoundFork.Driver\x64\Release\SoundFork.Driver
    $DriverBuildDir = Join-Path $RepoRoot "src\SoundFork.Driver\x64\$Configuration\SoundFork.Driver"
    if (Test-Path (Join-Path $DriverBuildDir "SoundForkSpeaker.inf")) {
        $TargetDriverDir = Join-Path $OutputDir "driver"
        New-Item -ItemType Directory -Force $TargetDriverDir | Out-Null
        Copy-Item "$DriverBuildDir\*" $TargetDriverDir -Recurse -Force
        Write-Host "Included driver package from $DriverBuildDir"
    }
    else {
        Write-Host "Note: Built driver package not found at $DriverBuildDir; app packaged without driver binaries."
    }

    $ZipPath = "$OutputDir.zip"
    if (Test-Path $ZipPath) {
        Remove-Item $ZipPath -Force
    }

    Compress-Archive -Path "$OutputDir\*" -DestinationPath $ZipPath
    Write-Host "Release package ready: $ZipPath"
}
finally {
    Pop-Location
}
