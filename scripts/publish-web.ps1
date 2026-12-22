#!/usr/bin/env pwsh
# Publishes CoreEssentials.Playground.Web (MonoGame 3.8.7-preview.1 WebGL2) to
# CoreEssentials.Playground.Web/bin/<Configuration>/net10.0/publish/wwwroot.
#
# Prerequisites (see docs/WebGL2.md):
#   - .NET 10 SDK + `dotnet workload install wasm-tools`
#   - MonoGame source at $env:MONOGAME_PATH with the browser-wasm native
#     runtime built and the WebGL2 runtime packages packed into
#     $env:MONOGAME_PATH\Artifacts\nuget (CoreEssentials.Playground.Web/nuget.config points there).
#
# Usage: ./scripts/publish-web.ps1 [-Configuration Debug|Release]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug'
)

dotnet publish "$PSScriptRoot/../CoreEssentials.Playground.Web/CoreEssentials.Playground.Web.csproj" --configuration $Configuration
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Published to $PSScriptRoot/../CoreEssentials.Playground.Web/bin/$Configuration/net10.0/publish/wwwroot"
Write-Host "Serve it with: python -m http.server --directory <that path>"
