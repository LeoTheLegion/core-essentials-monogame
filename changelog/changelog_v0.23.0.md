# Changelog: v0.23.0

Changes since `v0.22.0`.

## Added

- **ContainerComponent**: groups show/hide for a subtree. `Visible`, `Show()`, and `Hide()` cascade through `Entity.SetActive`. See [ContainerComponent](../docs/ContainerComponent.md).
- **StackComponent**: lays out children in a vertical or horizontal stack. Parameters: `Padding` (default `16`), `Spacing` (default `12`), `Horizontal` (default `false`). Hidden or inactive children take no space. See [StackComponent](../docs/StackComponent.md).
- **Button text alignment**: `ButtonComponent.TextHorizontalAlignment` (Left, Center, Right) and `TextVerticalAlignment` (Top, Center, Bottom). Both default to Center.
- **Logical render resolution**: UI scales with the window and stays crisp in screen space.
- **WebGL2 port**: CoreEssentials and the Playground run in the browser.
- **Coverage gate**: 80% line coverage is enforced, with an uncovered-lines report.

## Changed

- **Button text** is centered in its box by default. Buttons that relied on the old top-left text position will shift. Set `TextHorizontalAlignment` and `TextVerticalAlignment` to `Left` and `Top` to restore it.
- **GUI** is built on entity components. Myra is removed.
- **Target framework** moved to .NET 10.
- **Playground** runs as desktop only. Web debugging uses its own Edge profile.

## Fixed

- Playground (Web) debug launch.
- CodeQL and SonarQube findings in CoreEssentials and tests (easing math, debug draw null checks, spatial query complexity).
- `SpatialGrid` rectangle query now honors its containment contract.
- Easing, physics containment, scene parsing, and a mouse test (four known issues).
- `DestroyAfter` test is deterministic.
- GUI and physics regressions from the entity GUI work.

## Removed

- Dead XML layout `layout/main.xml` and its `Content.mgcb` entries.
- The "XML Layout Support" section of `docs/GUISystem.md`.
- Stale `GUIManager` references in comments.

## Build and release

- Release workflow publishes the NuGet package to the official source.
- Added a LICENSE file and set the package license in the project file.
