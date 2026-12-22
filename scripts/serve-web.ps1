#!/usr/bin/env pwsh
# Publishes CoreEssentials.Playground.Web and serves it over HTTP so the
# WebGL2 game can be opened in a browser.
#
# Usage: ./scripts/serve-web.ps1 [-Configuration Debug|Release] [-Port 8080]
#
# Prerequisites: .NET 10 SDK + `dotnet workload install wasm-tools`, and the
# locally built MonoGame WebGL2 packages (see docs/WebGL2.md).
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    [int]$Port = 8080
)

& (Join-Path $PSScriptRoot 'publish-web.ps1') -Configuration $Configuration
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$wwwroot = Join-Path $PSScriptRoot "../CoreEssentials.Playground.Web/bin/$Configuration/net10.0/publish/wwwroot"
if (-not (Test-Path $wwwroot)) {
    Write-Error "Publish output not found: $wwwroot"
    exit 1
}

Write-Host "Serving $wwwroot on http://localhost:$Port/ (Ctrl+C to stop)"
python -m http.server $Port --directory $wwwroot
