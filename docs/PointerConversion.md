# Pointer Conversion (Window Pixels to Logical Coordinates)

## Problem

Raw mouse and touch positions are reported in **window/canvas pixels**, not in logical
render-resolution coordinates. On desktop these usually match, but on the web (WebGL)
they do not:

- The canvas CSS size and the canvas drawing-buffer size differ (devicePixelRatio,
  responsive CSS sizing).
- The logical render target (e.g. 1280x720) is letterboxed inside the window, so the
  rendered area is smaller than the window.

Using raw positions for hit-testing produces a fixed offset or wrong hit results,
especially in WebGL builds.

## Solution

`CoreEssentials.Inputs.Input` provides conversion helpers that map window-pixel pointer
positions into logical coordinates using the game's `RenderResolution`, `ScalingMode`,
and the window client size (`Window.ClientBounds`, which on the web tracks the canvas
drawing-buffer size in device pixels).

## API

### `Input.TryWindowToLogical(Vector2 windowPosition, MainGame game, out Vector2 logicalPosition)`

Maps a window-pixel position into logical coordinates.

| Parameter | Description |
|---|---|
| `windowPosition` | Pointer position in window/canvas pixels (the space `Mouse.GetState().Position` reports). |
| `game` | The game providing `RenderResolution`, `ScalingMode`, and window size. |
| `logicalPosition` | Output: pointer position in logical coordinates. |

Returns `true` when the pointer maps inside the rendered area; `false` when it falls in a
letterbox/pillarbox bar or outside the window.

### `Input.TryWindowToLogical(Vector2 windowPosition, int logicalWidth, int logicalHeight, int windowWidth, int windowHeight, ScalingMode mode, out Vector2 logicalPosition)`

Pure overload with explicit sizes. Use when no `MainGame` instance is available (tools,
tests, custom hosts).

### `Input.TryMouseToLogical(MainGame game, out Vector2 logicalPosition)`

Convenience wrapper: converts the current `Input.Mouse.Position` (window pixels) into
logical coordinates.

## Example

```csharp
// In a component's update or input handler:
if (Input.Mouse.MouseDown &&
    Input.TryMouseToLogical(Game, out var logicalMouse))
{
    // logicalMouse is now in render-resolution space (e.g. 0..1280, 0..720).
    // Safe to hit-test against logical-space geometry and GUI bounds.
    if (myButton.Bounds.Contains(logicalMouse))
    {
        // clicked
    }
}
```

Explicit-size overload:

```csharp
if (Input.TryWindowToLogical(rawPosition, 1280, 720, windowWidth, windowHeight,
        ScalingMode.Fit, out var logical))
{
    // use logical
}
```

## Notes

- The conversion uses the same destination rectangle as the render blit
  (`DisplayScaling.GetDestinationRectangle`), so a point that maps to logical space is
  exactly where the user sees the pointer on screen.
- `ScalingMode.Fit` and `ScalingMode.Integer` are both supported; integer scaling keeps
  pixel-perfect mapping.
- GUI hit-testing should always go through these helpers rather than raw
  `Mouse.GetState().Position`.