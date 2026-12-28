# Changelog: v0.23.2

Patch release fixing WebGL mouse pointer offset and adding MonoGame fork reference for Emscripten audio fix. Changes since `v0.23.1`.

## Fixed

- **WebGL mouse pointer offset.** Raw mouse position (SDL Emscripten → `MouseState`) is in canvas drawing-buffer device pixels, but was previously mapped through viewport dimensions. On WebGL the viewport is the logical render-target size (e.g. 1280x720), not the real canvas size, causing a fixed offset. `Input.TryWindowToLogical(MainGame)` now uses `Window.ClientBounds` (real canvas size) instead of viewport dimensions. Falls back to viewport when window not created.

## Added

- **Pure-size overload** `Input.TryWindowToLogical(Vector2, int logicalW, int logicalH, int windowW, int windowH, ScalingMode, out Vector2)` — testable without a live `MainGame`.
- **Helper** `Input.TryMouseToLogical(MainGame, out Vector2)` for one-liner conversion.
- **Tests** `InputPointerConversionTests.cs` with 5 tests covering window-size mapping, letterbox rejection, WebGL device-pixel mapping, integer mode, and shared mapping with `DisplayScaling`.
- **Docs** `docs/PointerConversion.md` with usage, parameters, and examples.

## Changed

- **`MainGame.RenderResolution` and `ScalingMode`** made `virtual` for testability.
- **MonoGame fork reference** added (temporary, for Emscripten audio catch-up fix) with local feed in `nuget.config`. Will be removed once PR libsdl-org/SDL 17076 merges and a stock MonoGame release includes the fix.