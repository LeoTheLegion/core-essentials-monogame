# Render Resolution and Scaling

The game draws every frame into a fixed logical render target (default **1280×720**), then scales that image to the window. Window size only changes sharpness, not layout or pixel size, so pixel art looks the same at 1080p and 4K.

## Parameters

| Setting | Where | Default | Description |
|---|---|---|---|
| `RenderResolution` | `MainGame` property, or `RenderConfig.xml` | `1280×720` | Logical size the scene, post-passes, and GUI draw at. |
| `ScalingMode` | `MainGame` property, or `RenderConfig.xml` | `Fit` | `Fit` keeps the aspect ratio at any scale. `Integer` uses whole-number multiples only, with bars for the remainder. |
| Window size | `Graphics.PreferredBackBufferWidth/Height` | `1920×1080` | Real window pixels. Desktop and web playgrounds set `1280×720`. |

Sampling is always point (`SamplerState.PointClamp`), so pixel edges stay sharp.

## Config file

`CoreEssentials.Playground/Content/Config/RenderConfig.xml`, loaded in `LoadContent`:

```xml
<RenderConfig>
    <RenderResolution width="1280" height="720" />
    <ScalingMode>Fit</ScalingMode>
</RenderConfig>
```

If the file is missing or invalid, the code defaults above are used.

## Example

Set the resolution in code instead of the config file:

```csharp
public class MyGame : MainGame
{
    public MyGame()
    {
        RenderResolution = new Point(320, 180);   // small pixel-art canvas
        ScalingMode = ScalingMode.Integer;         // exact 4x, 6x, ... on a 1280x720 window
    }
}
```

Mouse input is mapped into logical space automatically, so `ButtonComponent` hit-tests match what is drawn, including the letterbox bars (clicks on bars are ignored).

## Web

The canvas keeps a 16:9 aspect ratio, centered in the host page (`index.html`), with letterboxing where the browser window has a different ratio.
