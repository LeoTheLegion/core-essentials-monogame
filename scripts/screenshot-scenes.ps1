#!/usr/bin/env pwsh
#
# Scene screenshot harness.
#
# Launches every scene registered in the scene manifest (CoreEssentials.Playground/Content/scenes.xml,
# the <GameScenes> list, in order) for a fixed number of seconds, capturing one settled-frame PNG
# per scene via the Desktop head's --capture option (a GPU backbuffer readback, so the shots show
# the running scene, not the loading screen). A scene "passes" when its process exits cleanly and a
# non-empty PNG was written; the PNGs are left in -OutputDir for inspection.
#
# Usage:
#   ./scripts/screenshot-scenes.ps1                                  # every manifest scene, 6s each
#   ./scripts/screenshot-scenes.ps1 -Seconds 8 -NoFocusPause
#   ./scripts/screenshot-scenes.ps1 -Scenes GuiAnchorDemo.xml,HomeScene.xml
#   ./scripts/screenshot-scenes.ps1 -OutputDir "C:\shots"             # default: <repo>\artifacts\scene-screenshots
#
param(
    [double]$Seconds = 6.0,
    [string[]]$Scenes = @(),
    [switch]$NoFocusPause = $false,
    [string]$OutputDir = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$contentDir = Join-Path $repoRoot "CoreEssentials.Playground/Content"
$project = Join-Path $repoRoot "CoreEssentials.Playground.Desktop"
$manifestPath = Join-Path $contentDir "scenes.xml"

if ($OutputDir -eq "") {
    $OutputDir = Join-Path $repoRoot "artifacts\scene-screenshots"
}
New-Item -ItemType Directory -Force $OutputDir | Out-Null

if (-not (Test-Path $manifestPath)) {
    Write-Error "Scene manifest not found at $manifestPath. Create it (see docs/SceneManifest.md) — the core requires it for name-based scene loads."
}

# The registered game scenes: <GameScenes> entries in scenes.xml, in order.
function Get-RegisteredScenes {
    [xml]$manifest = Get-Content $manifestPath
    @($manifest.Scenes.GameScenes.Scene) | ForEach-Object { $_.Name }
}

$sceneFiles = if ($Scenes.Count -gt 0) { $Scenes } else { Get-RegisteredScenes }

if ($sceneFiles.Count -eq 0) {
    Write-Error "No scenes registered in the manifest at $manifestPath."
}

Write-Host "Building playground (desktop head)..." -ForegroundColor Cyan
dotnet build $project --nologo -v q
if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed; aborting screenshot run."
}

$exe = Join-Path $project "bin\Debug\net10.0-windows\CoreEssentials.Playground.Desktop.exe"
if (-not (Test-Path $exe)) {
    Write-Error "Desktop exe not found after build: $exe"
}

$results = @()
foreach ($scene in $sceneFiles) {
    $leaf = [System.IO.Path]::GetFileName($scene)
    $shot = Join-Path $OutputDir ($leaf -replace '\.xml$', '.png')
    $log = Join-Path $OutputDir ($leaf -replace '\.xml$', '.log')
    Remove-Item $shot -ErrorAction SilentlyContinue

    Write-Host "`n=== Capturing scene: $scene (for $Seconds s) ===" -ForegroundColor Cyan

    $runArgs = @("--scene", $scene, "--run-for", $Seconds, "--capture", $shot)
    if ($NoFocusPause) { $runArgs += "--no-focus-pause" }
    & $exe @runArgs > $log 2>&1
    $code = $LASTEXITCODE

    $captured = (Test-Path $shot) -and ((Get-Item $shot).Length -gt 0)
    if ($code -eq 0 -and $captured) {
        $status = "PASS"
        Write-Host "[$status] $scene -> $shot" -ForegroundColor Green
    } else {
        $status = "FAIL"
        Write-Host "[$status] $scene (exit code $code, captured=$captured)" -ForegroundColor Red
        Get-Content $log | Select-Object -Last 20
    }

    $results += [pscustomobject]@{ Scene = $scene; Status = $status; ExitCode = $code; Screenshot = $shot; Log = $log }
}

Write-Host "`n=================== Screenshot Summary ===================" -ForegroundColor Cyan
$results | Format-Table -AutoSize
$failed = @($results | Where-Object { $_.Status -eq "FAIL" })

if ($failed.Count -gt 0) {
    Write-Host ("{0} of {1} scene(s) FAILED." -f $failed.Count, $results.Count) -ForegroundColor Red
    exit 1
} else {
    Write-Host ("All {0} scene(s) captured." -f $results.Count) -ForegroundColor Green
    exit 0
}
