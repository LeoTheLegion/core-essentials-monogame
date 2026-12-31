# Sprite System

The `Sprite` asset is the single, unified drawable type in CoreEssentials. One type handles both a **static** sprite (a single `texture2d` frame) and an **animated** sprite (an N-frame `spritesheet` sequence with a frame rate). A static sprite is simply a one-frame sprite, so there is no separate `AnimatedSprite` type.

## Source Types

A `Sprite` is backed by one of two source types, declared in its XML definition:

| Source Type | Frames | Notes |
|-------------|--------|-------|
| `texture2d` | 1 | A single texture. Uses the per-sprite `Origin` and `Size` from XML. |
| `spritesheet` | N | A grid of frames from a `SpriteSheet`. Uses a `Frames` sequence (or a single `Frame`) and an optional `FrameRate`. |

## Loading a Sprite

```csharp
// Static sprite (single texture2d frame)
var ball = AssetManager.LoadAsset<Sprite>("ball_sprite.xml");

// Animated sprite (spritesheet sequence)
var walk = AssetManager.LoadAsset<Sprite>("character_anim_walk.xml");
```

## API

| Member | Type | Description |
|--------|------|-------------|
| `Texture` | `Texture2DAsset?` | The underlying texture (for `texture2d`). `null` for `spritesheet` sources. Used by instanced rendering/batching. |
| `SpriteSheet` | `SpriteSheet?` | The underlying sheet (for `spritesheet`). `null` for `texture2d`. |
| `FrameCount` | `int` | Number of frames in the sequence (1 for a static sprite). |
| `FrameRate` | `float` | Seconds per frame (i.e. `1 / frames-per-second`). |
| `Frames` | `int[]?` | The sprite-sheet frame indices in the sequence. |
| `SpriteSize` | `Vector2` | Size of a single frame (alias of `GetSize()`). |
| `GetSize()` | `Vector2` | Size of a single frame in pixels. |
| `Draw(...)` | `void` | Draws the first frame. Several overloads (rotation, scale, effects, layer depth). |
| `DrawFrame(...)` | `void` | Draws a specific frame index. For a `texture2d` sprite the index is ignored. |

### Drawing

```csharp
// Draw the first frame (static sprite or the first animation frame)
sprite.Draw(spriteBatch, position, Color.White, rotation: 0f,
            effects: SpriteEffects.None, layerDepth: 0f);

// Draw a specific frame (animated sprite)
sprite.DrawFrame(spriteBatch, position, frameIndex: 3, color: Color.White,
                 rotation: 0f, effects: SpriteEffects.None, layerDepth: 0f);
```

### Drawing with `SpriteDrawOptions`

To draw a frame with a scale (or to pass all draw settings explicitly), use the `SpriteDrawOptions` overload of `DrawFrame`. `SpriteDrawOptions` is a parameter object bundling rotation, scale, effects, and layer depth; all members have defaults, and a `null` `Scale` means `Vector2.One`.

| Member | Type | Default | Description |
|--------|------|---------|-------------|
| `Rotation` | `float` | `0f` | Rotation angle in radians. |
| `Scale` | `Vector2?` | `null` (`Vector2.One`) | Scale to apply to the sprite. |
| `Effects` | `SpriteEffects` | `SpriteEffects.None` | Flipping effects. |
| `LayerDepth` | `float` | `0f` | Layer depth to draw at (0 to 1). |

```csharp
// Draw a specific frame with rotation, scale, effects, and layer depth
sprite.DrawFrame(spriteBatch, position, frameIndex: 3, color: Color.White,
                 new SpriteDrawOptions(rotation: 0.5f, scale: new Vector2(2f, 2f),
                                       effects: SpriteEffects.FlipHorizontally, layerDepth: 0.5f));

// Defaults only: no rotation, Vector2.One scale, no effects, layer depth 0
sprite.DrawFrame(spriteBatch, position, frameIndex: 3, color: Color.White, new SpriteDrawOptions());
```

> **Note:** The old unconditional red debug outline (`Debug.Primitives.DrawRectangle(..., Color.Red)`) that was drawn around every sprite has been removed. Debug bounds are now the responsibility of the entity debug visualization system, not the sprite draw path.

## XML Schema

A `Sprite` is defined by a `SpriteData` XML document that supports **both** source types:

```xml
<?xml version="1.0" encoding="utf-8"?>
<SpriteData xmlns="https://schemas.coreessentials.monogame/2025/sprite">
  <SourceType>spritesheet</SourceType>
  <Source>character_sheet.xml</Source>
  <PixelsPerUnit>1</PixelsPerUnit>
  <Frames>36,37,38,39,40,41,42,43</Frames>
  <FrameRate>11</FrameRate>
</SpriteData>
```

| Element | Required | Description |
|---------|----------|-------------|
| `SourceType` | Yes | `texture2d` or `spritesheet`. |
| `Source` | Yes | Asset name — a texture for `texture2d`, a sprite sheet for `spritesheet`. |
| `PixelsPerUnit` | No | Source pixels per game unit (Unity-style PPU). World size = source pixels ÷ `PixelsPerUnit`. Default `1` (native pixels are game units). |
| `Origin` | No | Pivot point in **source-pixel** coordinates for rotation/positioning. Drawn geometry reports the origin divided by `PixelsPerUnit`. |
| `Frames` | No | Comma-separated sprite-sheet frame indices. Defaults to the single `Frame`, then to `0`. |
| `FrameRate` | No | Frames per second (default 10). |
| `Frame` | No | Single frame to use when no `Frames` list is provided. |

A static `texture2d` sprite:

```xml
<?xml version="1.0" encoding="utf-8"?>
<SpriteData xmlns="https://schemas.coreessentials.monogame/2025/sprite">
  <SourceType>texture2d</SourceType>
  <Source>ball</Source>
  <PixelsPerUnit>18.75</PixelsPerUnit>
  <Origin>
    <X>600</X>
    <Y>600</Y>
  </Origin>
</SpriteData>
```

The example above shows a 1200×1200 texture rendered at 64×64 game units
(1200 ÷ 18.75), pivoting on its pixel center. There is no separate `Size`
element: `PixelsPerUnit` is the single source of truth for sprite scale, so
`Sprite.GetSize()` and `Sprite.GetOrigin()` always agree with what is drawn.

## Rendering via a Component

The idiomatic way to render a sprite is through a `SpriteComponent` (see [Entity System](EntitySystem.md)). For animated sprites, pair it with an `AnimationComponent` — see [Animation Component](AnimationComponent.md).

```csharp
// Static sprite
AddComponent(new SpriteComponent(AssetManager.LoadAsset<Sprite>("ball_sprite.xml")));
```

### Declarative loading via `SpriteAsset`

A `Sprite` is a runtime object, so XML scene/prefab files can't reference it directly — the string→asset
bridge lives in code. The built-in components close that gap with plain string properties resolved
through the `AssetManager` on attach:

- **`SpriteComponent.SpriteAsset`** — loads the named sprite and assigns it to `Sprite`. A sprite
  assigned explicitly in code always wins over the asset. A missing asset is logged and swallowed
  (the component attaches with a null sprite).
- **`AnimationComponent.SpriteAsset` + `AnimationName`** — loads the named animated sprite, registers
  it as an animation under `AnimationName`, and starts playing it. Code-registered animations under
  that name win over the asset.

```xml
<!-- Static: one component declares its own visual -->
<Component Type="SpriteComponent">
    <Properties>
        <Property Name="Origin" Value="0.5,0.5" />
        <Property Name="SpriteAsset" Value="Sprites/ball_sprite.xml" />
    </Properties>
</Component>

<!-- Animated: the same asset drives both rendering and the walk cycle -->
<Component Type="SpriteComponent">
    <Properties>
        <Property Name="SpriteAsset" Value="Sprites/character_anim_walk.xml" />
    </Properties>
</Component>
<Component Type="CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn.AnimationComponent">
    <Properties>
        <Property Name="SpriteAsset" Value="Sprites/character_anim_walk.xml" />
        <Property Name="AnimationName" Value="walk" />
    </Properties>
</Component>
```

Both properties are settable public properties, so a save component can persist them by reading the values directly (the sprite asset itself is reloaded in `OnAttach` from its `SpriteAsset` name).

## Instanced Rendering / Batching

`Sprite.Texture` exposes the underlying texture for entities that use texture-based batching. For `spritesheet` sources `Texture` is `null` (the sheet is not batched directly), so such entities render through the no-texture path.

```csharp
// Register a sprite's texture for instanced rendering
RegisterForInstancedRendering(sprite); // uses sprite.Texture
```

### Effect as an additional grouping key

In addition to the z-layer → texture grouping above, each sprite entity has a companion `ShaderComponent` that owns its per-sprite shader (effect + uniforms). MonoGame applies an effect at `SpriteBatch.Begin`, so within each texture group the render pipeline **partitions entities by their effective effect** and opens a dedicated `Begin`/`End` for each distinct effect. A sprite with no effect (the auto-created basic shader) stays in the default batch — when every entity has no effect this is exactly one `Begin(null)`/`End`, i.e. unchanged behavior. See [Render Pipeline](RenderPipeline.md) for the full model, the projection convention, and a worked example.

## Related

- [Animation Component](AnimationComponent.md) — drives named animations on an entity.
- [Sprite Scaling](SpriteScaling.md) — working with sprite scale and origin.
