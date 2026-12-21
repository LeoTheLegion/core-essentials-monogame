# .NET 10 Port and CodeQL Hardening

## .NET 10 port

All projects now target `net10.0`:

| Project | Target |
| --- | --- |
| `CoreEssentials` | `net10.0` |
| `CoreEssentials.Playground` | `net10.0` |
| `CoreEssentials.Playground.Desktop` | `net10.0-windows` |
| `CoreEssentials.Playground.Web` | `net10.0` (`browser-wasm`) |
| `CoreEssentials.Tests` | `net10.0-windows` |

`global.json` pins the SDK to the `10.0.100` band with `latestFeature`
roll-forward. CI and release workflows use `dotnet-version: 10.0.x`.

MonoGame 3.8.2.1105 only ships `net8.0` / `net8.0-windows` assemblies, so
the net10.0 projects resolve them via the SDK's nearest-TFM rule — no
package upgrade was required. `Microsoft.SourceLink.GitHub` is pinned to
`10.0.102`. Its transitive `Microsoft.Build.Tasks.Git` 10.0.102 dependency had
a moderate `NU1902` advisory, so `CoreEssentials.csproj` references
`Microsoft.Build.Tasks.Git` `11.0.100-rc.3.26522.148` directly to override it.
This is a build-time-only package and is not shipped with the library.

## CodeQL

Previously there was no CodeQL workflow at all. `.github/workflows/codeql.yml`
now runs the `security-extended` query pack on push, pull request, and a
weekly schedule, using `.github/codeql/codeql-config.yml` (all C# projects;
`bin/`, `obj/`, and the web head's `wwwroot` are ignored).

The workflow builds `CoreEssentials` only: the desktop/test heads need the
MonoGame content-builder tooling and the web head needs the locally built
MonoGame WebGL2 packages, neither of which is available on a hosted runner.
CodeQL still scans those projects' source through the extractor.

### Fixes made alongside the workflow

- **XXE / DTD attacks** (`cs/xml-xee`, `cs/unbounded-internet-access` class):
  every XML entry point now parses through `CoreEssentials.Utils.SafeXml`,
  which uses `XmlReaderSettings` with `DtdProcessing.Prohibit` and no
  resolver. This covers `XDocument.Parse` in `EntitySerializer`,
  `EntityPrefabLoader`, `GameStateSerializer`, `SceneParser`, `SceneManifest`,
  and `PhysicsConfig`, and `XmlSerializer.Deserialize` in `Sprite`, `SpriteSheet`,
  and `AudioClip`. Malformed input still surfaces as `XmlException`
  (wrapped as `FormatException` where the caller already did so).
- **Path injection** (`cs/path-injection`): `XMLAsset.Load` resolves the
  asset name against `<AppContext.BaseDirectory>/Content` and rejects any
  name (`..` segments or an absolute path) whose full path escapes the
  Content root.
- **Non-thread-safe randomness**: `GameRandom` now uses a `[ThreadStatic]`
  `Random` per thread instead of one shared instance, which could corrupt
  state under parallel access.

The XML-to-type activation paths (`Type.GetType` / `Activator.CreateInstance`
in `EntitySerializer` and `EntityPrefabLoader`) are intentional: game content
is developer-authored XML naming component/entity types, and resolution is
constrained to types assignable to `Entity` / `EntityComponent`. They are
left as-is rather than suppressed.

## Running the web playground

- Launch config **Playground (Web)** in VS Code (F5): publishes via
  `scripts/serve-web.ps1` (a `build-web` background task) and opens
  `http://localhost:8080/` in the browser. No coreclr debugger attach is
  possible for `browser-wasm`; debug with the browser's DevTools.
- Or from a terminal: `./scripts/serve-web.ps1` (publish + serve), or
  `./scripts/publish-web.ps1` then `python -m http.server --directory
  CoreEssentials.Playground.Web/bin/Debug/net10.0/publish/wwwroot`.
