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

    Write-Host "Publishing SoundFork.DriverSetup ($Configuration, Win-x64, Self-Contained)..."
    dotnet publish Src\SoundFork.DriverSetup\SoundFork.DriverSetup.csproj `
        -c $Configuration `
        -r win-x64 `
        --self-contained true `
        -p:Platform=x64 `
        -p:PublishSingleFile=true `
        -o $OutputDir

    if ($LASTEXITCODE -ne 0) {
        throw "Dotnet Publish (DriverSetup) Failed."
    }

    # Copy Installer/Uninstaller Scripts
    Copy-Item (Join-Path $PSScriptRoot "InstallSoundFork.ps1") $OutputDir -Force
    Copy-Item (Join-Path $PSScriptRoot "UninstallSoundFork.ps1") $OutputDir -Force
    Copy-Item (Join-Path $RepoRoot "THIRD-PARTY-NOTICES.md") $OutputDir -Force
    Copy-Item (Join-Path $RepoRoot "LICENSE") $OutputDir -Force

    # Include SoundFork Speaker Driver Package If Built & Signed In Src\SoundFork.Driver\x64\Release\SoundFork.Driver
    $DriverBuildDir = Join-Path $RepoRoot "Src\SoundFork.Driver\x64\$Configuration\SoundFork.Driver"
    $TargetDriverDir = Join-Path $OutputDir "driver"
    if (Test-Path (Join-Path $DriverBuildDir "SoundForkSpeaker.inf")) {
        New-Item -ItemType Directory -Force $TargetDriverDir | Out-Null
        Copy-Item "$DriverBuildDir\*" $TargetDriverDir -Recurse -Force
        Write-Host "Included SoundFork Speaker Driver From $DriverBuildDir"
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

    $IsccCandidates = @(
        (Get-Command iscc.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue),
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    ) | Where-Object { $_ -and (Test-Path $_) }

    $IsccPath = $IsccCandidates | Select-Object -First 1
    if ($IsccPath) {
        Write-Host "Building Windows Installer (.exe) via Inno Setup..."
        $ResolvedOutputDir = (Resolve-Path $OutputDir).Path
        & $IsccPath "/DSourceDir=$ResolvedOutputDir" (Join-Path $PSScriptRoot "SoundFork.iss")
        if ($LASTEXITCODE -ne 0) {
            throw "Inno Setup compilation failed."
        }
        Write-Host "Windows Installer Ready: dist\SoundFork-Setup-win-x64.exe"
    }
    else {
        Write-Host "Note: Inno Setup 6 (ISCC.exe) not found; skipped .exe installer build."
    }
}
finally {
    Pop-Location
}
