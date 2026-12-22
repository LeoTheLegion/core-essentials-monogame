# Running CoreEssentials on Web (WebGL2)

CoreEssentials can run in the browser as a WebAssembly (WASM) app on top of
MonoGame's **WebGL2** platform — the SDL2 + Emscripten backend added in
[MonoGame v3.8.7-preview.1](https://github.com/MonoGame/MonoGame/releases/tag/v3.8.7-preview.1)
(PR [#9559](https://github.com/MonoGame/MonoGame/pull/9559)). The
`CoreEssentials.Playground.Web` project is a thin head that reuses the shared
`CoreEssentials` library (`net10.0`) and the shared `CoreEssentials.Playground`
library (demo components + `Content/`), booting the same data-driven scenes as
the desktop head.

> **Status: spike.** The WebGL2 runtime packages are not yet published to
> nuget.org, so `CoreEssentials.Playground.Web` consumes locally built packages
> from a local NuGet feed. See [Building the MonoGame runtime packages](#building-the-monogame-runtime-packages-from-source)
> below. Everything else — scene boot, `SpriteFont` text, entity GUI, sprites,
> shaders, and audio — works end to end (verified headless with Playwright +
> SwiftShader, including the RenderPipelineDemo startup scene).

## Prerequisites

- **.NET 10 SDK** (all projects target `net10.0`; `global.json` pins the 10.0.100 band with `latestFeature` roll-forward).
- **wasm-tools workload**: `dotnet workload install wasm-tools`
- **CMake + Ninja** (native runtime build only).
- **Git** with submodules.

## Building the MonoGame runtime packages from source

The WebGL2 runtime is packaged from the MonoGame source tree. Clone it next to
this repo and build the native browser-wasm runtime, then pack the two packages
and copy them into the local feed. CI does this automatically: it clones
MonoGame at `v3.8.7-preview.1` into `../MonoGame` and packs the same three
packages into `../local-nuget` (see `.github/workflows/ci.yml`). The local
manual steps below are for building the packages by hand:

```powershell
git clone --depth 1 --branch v3.8.7-preview.1 https://github.com/MonoGame/MonoGame.git C:\repo\MonoGame
git -C C:\repo\MonoGame submodule update --init --recursive

# Native runtime: SDL2 + FAudio + mgruntime for Emscripten (wasm-tools ships
# Emscripten; the CMake preset discovers it via DOTNET_ROOT).
$env:Path = "C:\Program Files\CMake\bin;$env:LOCALAPPDATA\ninja;$env:Path"
$env:DOTNET_ROOT = "C:\Program Files\dotnet"
Set-Location C:\repo\MonoGame\native\monogame\browser-wasm
cmake --preset browser-wasm-release
cmake --build --preset browser-wasm-release
```

The native build needs the built-in effect headers (`*.ogl.mgfxo.h`) in
`native/monogame/opengl`. Generate them once with `mgfxc` (see
`build/BuildShaders/BuildShadersOGLTask.cs` in the MonoGame tree):

```powershell
dotnet build C:\repo\MonoGame\Tools\MonoGame.Effect.Compiler\MonoGame.Effect.Compiler.csproj -c Release
# For each .fx in MonoGame.Framework/Platform/Graphics/Effect/Resources:
dotnet C:\repo\MonoGame\Artifacts\MonoGame.Effect.Compiler\Release\mgfxc.dll <file>.fx <name>.ogl.mgfxo.h /Profile:OpenGL
# Copy the generated headers into native/monogame/opengl, then rebuild the native preset.
```

Then pack and stage the packages:

```powershell
dotnet pack C:\repo\MonoGame\src\NuGetPackages\MonoGame.Runtime.Browser.WebGL2\MonoGame.Runtime.Browser.WebGL2.csproj -c Release
dotnet pack C:\repo\MonoGame\MonoGame.Framework\MonoGame.Framework.Native.csproj -c Release -p:DisableNativeBuild=true
dotnet pack C:\repo\MonoGame\Tools\MonoGame.Content.Builder.Task\MonoGame.Content.Builder.Task.csproj -c Release -p:DisableNativeBuild=true

New-Item -ItemType Directory -Force C:\repo\local-nuget
Copy-Item C:\repo\MonoGame\src\NuGetPackages\MonoGame.Runtime.Browser.WebGL2\bin\Release\*.nupkg C:\repo\local-nuget\
Copy-Item C:\repo\MonoGame\Artifacts\MonoGame.Framework\Native\Release\MonoGame.Framework.Native.*.nupkg C:\repo\local-nuget\
Copy-Item C:\repo\MonoGame\Artifacts\MonoGame.Content.Builder.Task\Release\*.nupkg C:\repo\local-nuget\
```

The repo's `nuget.config` already points at `..\local-nuget`, relative to the
repo. Once the official packages are published, delete the local feed entry and
pin the `3.8.*-*` prerelease versions instead.

## Project layout

The Playground is split into one shared library plus two deployment heads:

| Project | Purpose |
|---|---|
| `CoreEssentials.Playground` (`net10.0` library) | Demo components (`Components/`), `SceneLaunchOptionsParser`, and the shared `Content/` sources (scenes, templates, sprites, audio, effects, fonts). No platform package. |
| `CoreEssentials.Playground.Desktop` (`net10.0-windows` exe) | WindowsDX head: `Program.cs` (CLI `--scene`/`--run-for`/`--no-focus-pause`), manifest/icon, builds shared `Content` for Windows. |
| `CoreEssentials.Playground.Web` (`net10.0` `browser-wasm` exe) | WebGL2 head: `Program.cs` (`BrowserGame.RunAsync`), `WebGame`, `TrimInfo.xml`, host page; builds the same shared `Content` for WebGL2. |

Web-specific files:

| Path | Purpose |
|---|---|
| `CoreEssentials.Playground.Web/CoreEssentials.Playground.Web.csproj` | `net10.0`, `browser-wasm`, `MonoGamePlatform=WebGL2`, `WasmBuildNative=true`; references the shared Playground library and its `Content.mgcb`. |
| `CoreEssentials.Playground.Web/WebGame.cs` | Subclass of `MainGame` (no desktop-only setup). Its static constructor force-loads the Playground assembly so scene XML type discovery (`AppDomain.GetAssemblies()`) finds the demo components. |
| `CoreEssentials.Playground.Web/TrimInfo.xml` | Trimming roots: the whole `CoreEssentials` and `CoreEssentials.Playground` assemblies, because `AssetManager`/`SceneParser` activate types via `Activator.CreateInstance`/`Assembly.GetTypes()`. Uses `fullname` attributes (this ILLink version ignores `name`). |
| `CoreEssentials.Playground.Web/wwwroot/index.html` | Host page from the MonoGame web template (canvas + loading/error overlay). |
| `CoreEssentials.Playground.Web/wwwroot/Content/` | **Generated** by the content builder task during build (built `*.xnb` + copied XML); gitignored. Never edit by hand. |

## Building and running

```powershell
./scripts/publish-web.ps1                    # Debug
./scripts/publish-web.ps1 -Configuration Release
python -m http.server --directory CoreEssentials.Playground.Web/bin/Debug/net10.0/publish/wwwroot
# Open http://localhost:8000
```

Content is built automatically on publish by `MonoGame.Content.Builder.Task`
(`MGCBCommand` points at the locally built preview `mgcb.dll`; there is no
dotnet-tool manifest for the preview yet). The task builds the shared
`CoreEssentials.Playground/Content/Content.mgcb` with `/platform:WebGL2` and
copies the result into `wwwroot/Content`, where it publishes as static web
assets; the MonoGame web host
fetches them and stages them into the Emscripten MEMFS, so `ContentManager`
and `File.ReadAllText` under `AppContext.BaseDirectory` work as on desktop.

## What works today (verified)

- Boot from `scenes.xml` manifest → loading scene → startup scene
  (RenderPipelineDemo: sprites, per-sprite `Glow`/`GlowHalo` effects, vignette
  post pass, `TextComponent` labels).
- Entity GUI: `LabelComponent`/`ButtonComponent`/`PanelComponent`/`GridComponent`
  with `SpriteFont` text (see [EntityGUI.md](./EntityGUI.md)).
- `StickyLog` diagnostics overlay (entity-based).
- Input via `Input.Mouse`/`Input.Keyboard` (SDL2/Emscripten).
- Audio assets build for WebGL2 (WAV→PCM, OGG→MP3 for Safari compatibility);
  the audio scenes (CharacterScene) are staged but not yet exercised headlessly.

## Known limitations

- **WebGL2 platform gaps** (tracked in MonoGame [#9544](https://github.com/MonoGame/MonoGame/issues/9544)):
  no gamepad vibration, no mouse XButtons, no mouse lock, no independent MRT
  blend states (single-output shaders work).
- **Shaders are dual-profile**: the demo `.fx` files use `SV_Target` /
  `Texture2D.Sample` and guard the compile target with `#if defined(SM4)`
  (`vs_4_0_level_9_1`/`ps_4_0_level_9_1` for DX11, `vs_3_0`/`ps_3_0` for
  OpenGL/WebGL2). New shaders must follow the same pattern.
- **Content casing**: the web host fetches case-sensitively, so sprite XML
  `<Source>` values must match the built XNB's filename casing exactly
  (e.g. `Sprites/ball` → `ball.png`, not `Ball.png`).
- **Textures need `mgpipeline`**: building WebGL2 textures requires the native
  `mgpipeline.dll` next to `mgcb.dll` (built with premake5 + MSBuild; see
  `MonoGame.Framework.Content.Pipeline.csproj`'s `BuildMGCPW` target).
- **Trimming**: `TrimInfo.xml` roots the whole `CoreEssentials` and
  `CoreEssentials.Playground` assemblies. Tighten it once the web-supported
  surface is known; the reflection-based component discovery is the long-term fix.
- **Debug builds** publish without AOT; `Release` sets `RunAOTCompilation=true`
  (from the web template).
