# Entity GUI

CoreEssentials' GUI is **entity-focused**: there is no widget tree, no GUI
engine, and no separate render pass. GUI elements are ordinary entities with
drawable components, positioned by their entity transform and drawn through the
same `Entity.Render` → `IDrawableComponent` path as sprites. Fonts are MonoGame
`SpriteFont` assets built by the content pipeline (`*.spritefont` → `*.xnb`).

All components live in `CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn`.

## Components

| Component | Purpose |
|---|---|
| `CanvasComponent` | Marks an entity as the root of a UI subtree (the entity *is* the canvas). |
| `LabelComponent` | Draws `SpriteFont` text at the entity's position, optionally aligned in its canvas. |
| `ButtonComponent` | Draws a background (tint or sprite) plus text; polls `Input.Mouse` and raises `Clicked`. |
| `PanelComponent` | Draws a background quad/texture behind child GUI components. |
| `GridComponent` | Lays out child entities into proportion-weighted rows/columns. |
| `AnchorComponent` | Pins an entity to a normalized anchor point of its canvas (Unity RectTransform style). |

## Canvas

Attach one `CanvasComponent` to a root entity. GUI components resolve the nearest
canvas by walking up the parent chain; a missing canvas throws
`InvalidOperationException` on attach. Children destroy recursively with the
parent, so one root canvas covers an entire HUD subtree.

```csharp
var hud = system.CreateEntity<GameObjectEntity>();
hud.AddComponent(new CanvasComponent(isScreenSpace: true));

var labelHost = new GameObjectEntity();
hud.AddChild(labelHost);
labelHost.AddComponent(new LabelComponent("Hello") { FontAsset = "Fonts/base" });
```

### Properties

| Property | Description |
|---|---|
| `IsScreenSpace` | `true` (default): rect is the game viewport; drawn in the identity-matrix pass after world entities, before debug overlays. `false`: rect is the explicit `Width`/`Height` in world units; drawn through the normal camera passes. |
| `Width` / `Height` | World-space rect size in world units. Ignored for screen-space canvases. |
| `GetCanvasSize()` | Effective rect: viewport for screen-space canvases (explicit size as fallback when no game is attached); explicit size, then viewport, for world-space. |

## Label

```csharp
var label = labelHost.AddComponent(new LabelComponent("Score: 0")
{
    FontAsset = "Fonts/base",     // .spritefont asset name; defaults to "Fonts/base"
    TextColor = Color.White,
    HorizontalAlignment = HorizontalAlignment.Center,
    VerticalAlignment = VerticalAlignment.Center,
});
```

- **Font**: resolved once on attach via `AssetManager.LoadAsset<FontAsset>` (the
  `SpriteComponent` pattern). Defaults to `Fonts/base` so XML that omits the property
  still renders. A missing/unloadable font logs and draws nothing. Font size is baked
  into the `.spritefont` asset — there is no runtime size.
- **Position**: when the owner carries an `AnchorComponent`, the anchor has already
  placed the entity's top-left on the anchor point (pivoting the content, see
  [Anchors](#anchors)) and the label draws at the entity's position. Otherwise, when a
  canvas ancestor exists, the position relative to the canvas entity acts as a margin
  offset and the alignment offset is applied on top of it. Alignment is computed from
  `SpriteFont.MeasureString` and the canvas rect at draw time.
- **Transform**: scale/rotation/opacity come from the entity itself
  (`Owner.Scale`, `Owner.Rotation`, `Opacity` on the component). `Width`/`Height`
  report the rendered (measured × scale) text size.
- **Live properties**: `Text`, `TextColor`, `Visible`, `Opacity` apply immediately.

## Button

```csharp
var button = host.AddComponent(new ButtonComponent("Save")
{
    FontAsset = "Fonts/base",
    BackgroundTint = new Color(40, 40, 40, 200),   // or BackgroundAsset = "Sprites/plate.xml"
});
button.Clicked += () => SaveState();
```

- **Background**: `BackgroundAsset` (sprite, stretched to fill, tinted by
  `BackgroundColor`) wins over `BackgroundTint`; null tint draws no background. The
  plate is the measured text size plus padding (8px horizontal, 4px vertical per
  side), floored at 32×20 so an unloaded font or short label still yields a visible
  plate — see `BackgroundSize`. Hit-testing uses the same plate size.
- **Input**: polled in `Update` from `Input.Mouse`. A click fires when the left
  button is released inside the button's screen-space bounds after being pressed
  inside them. `Enabled = false` suppresses input (and `Visible = false` hides).
- **Alignment/size**: same model as `LabelComponent`; the text draws at the entity's
  position and the plate extends from there.

## Panel and Grid

`PanelComponent` draws a `Width`×`Height` background quad or texture at the
entity's position (children are ordinary child entities drawn on top). With
`BackgroundAsset` set and all borders at zero the texture is stretched to fill
the panel. Set any of `BorderLeft`/`BorderRight`/`BorderTop`/`BorderBottom`
(texture pixels) to draw it **9-slice** instead: corners stay at natural size,
edges and center stretch to fill the remaining space — or repeat at natural
size when `TileEdges` is set (the last tile is clipped). Borders are clamped
to half the texture size so opposite borders never overlap.

```csharp
var panel = host.AddComponent(new PanelComponent
{
    Width = 400, Height = 200,
    BackgroundAsset = "Sprites/ui_panel.xml",
    BorderLeft = 32, BorderRight = 32, BorderTop = 16, BorderBottom = 16,
    TileEdges = true, // repeat edges/center instead of stretching them
});
```

In scene XML the same properties are set as component properties, e.g.
`<Property Name="BorderLeft" Value="32" />`.

`GridComponent` assigns child entities to rows/columns and positions their
`LocalPosition` at each cell's top-left on every `Update`:

```csharp
var grid = root.AddComponent(new GridComponent
{
    Width = 300, Height = 100, RowSpacing = 8, ColumnSpacing = 8,
    BackgroundTint = new Color(0, 0, 0, 100),
});
grid.ColumnProportions.AddRange(new[] { 1f, 2f }); // key column, value column
grid.SetRow(keyEntity, row); grid.SetColumn(keyEntity, 0);
grid.SetRow(valueEntity, row); grid.SetColumn(valueEntity, 1);
```

Proportions are relative weights per track (missing entries count as 1); spacing
is reserved between tracks. The grid draws its `BackgroundTint` quad when set.

## Anchors

`AnchorComponent` resolves the owning entity to `(Anchor * canvasRect) + Offset`
each frame, mirroring Unity's RectTransform. Use presets
(`AnchorPreset.MiddleCenter`, `BottomCenter`, …) or set `Anchor` directly. The anchor
point is the **pivot of the content**, not its top-left corner: when the owner carries
a label or button, the resolved point is shifted back by `content size × anchor`
(0 = left/top, 0.5 = center, 1 = right/bottom), so a `TopCenter` anchor centers the
text on the anchor and a `BottomRight` anchor puts the plate's bottom-right corner
there. `LabelComponent`/`ButtonComponent` then draw at the entity's position as-is.
Without a GUI component on the owner, the anchor point is the entity's top-left corner
as before.

**World-space canvases**: labels and buttons under a world-space canvas draw through
the camera-transformed batch, so their resolved canvas-relative position is re-based
on the canvas owner's world position before drawing. Screen-space canvases draw
through the identity batch, where canvas-relative coordinates are screen coordinates.

## XML scenes

Components are data-driven like any other. `Scale` in a component's `<Property>`
block is applied to the **entity** transform (the serializer migrates it for
`SpriteComponent`, `LabelComponent`, and `ButtonComponent`):

```xml
<Component Type="LabelComponent">
    <Properties>
        <Property Name="Text" Value="Core Essentials - data-driven boot" />
        <Property Name="TextColor" Value="White" />
        <Property Name="Scale" Value="2,2" />
        <Property Name="FontAsset" Value="Fonts/base" />
    </Properties>
</Component>
```

## Fonts

Ship a `*.spritefont` per size you need (e.g. `Fonts/base` at 12pt,
`Fonts/base_big` at 24pt) and build it for every platform you target:

```text
# Content.mgcb
#begin Fonts/base.spritefont
/importer:FontDescriptionImporter
/processor:FontDescriptionProcessor
/processorParam:PremultiplyAlpha=True
/build:Fonts/base.spritefont
```

The character region must cover every glyph used (ASCII 32–126 plus any extras
like `–`/`—`), or `SpriteFont.MeasureString` throws. `FontAsset` names are
relative to `Content.RootDirectory` (e.g. `Fonts/base`).

## Rendering

`EntitySystem.Draw` runs the world passes only (camera-transformed batches).
Screen-space GUI (entities under a screen-space `CanvasComponent`) is a separate
pass — `EntitySystem.DrawScreenSpaceGui` — rendered in its own identity-matrix
batch. `MainGame` calls it **after** the render pipeline's post passes, so
full-screen overlays (vignettes, color grades) dim the world but never the HUD.
`StickyLog` (diagnostics overlay) is itself an entity tree pumped and drawn by
`MainGame` alongside the scene.
