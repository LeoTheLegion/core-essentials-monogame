# Changelog: v0.24.0

Minor release adding Unity-style 9-slice scaling to `PanelComponent`, animation
features: keyframe transform animation and multi-animation sets, and Unity-style
Pixels Per Unit sprite scaling. Changes since `v0.23.2`.

## Added

- **9-slice panel backgrounds.** `PanelComponent` now draws its `BackgroundAsset` as nine regions when any of `BorderLeft`, `BorderRight`, `BorderTop` or `BorderBottom` is set: corners are drawn once at natural size, edges and center stretch to fill the remaining space, or repeat at natural size when `TileEdges` is set (the last tile is clipped to the remaining space). Borders are clamped to half the texture size so opposite borders never overlap. With all borders at zero the previous full-stretch behavior is unchanged.
- **`IGuiDrawTarget.DrawTextureRegion`** — draws a sub-rectangle of a texture into a destination rectangle, tinted. Implemented by `SpriteBatchGuiDrawTarget` and the test `RecordingDrawTarget`.
- **Tests** `GridPanelComponentTests` — five cases covering stretched regions, tiled edges with clipped last tile, border clamping, destination smaller than borders, and zero borders on one axis.
- **Keyframe transform animation.** `TransformClip` (sorted keyframes of position/rotation/scale, linear interpolation, per-channel hold), `TransformClipPlayer` (looping, speed, pause/stop, `ClipCompleted`), `TransformClipAsset` (`TransformClipData` XML), and `TransformAnimationComponent` (drives the owning entity's local transform; `ClipAsset` declarative loading). Registered with the `EntitySerializer` as `"TransformAnimationComponent"`.
- **Animation sets.** `AnimationSetAsset` (`AnimationSetData` XML) declares several named animations sharing one sprite sheet, each with looping/speed/flip defaults. `AnimationComponent.AnimationSetAsset` loads a set on attach and plays `AnimationName` if present.
- **Tests** `TransformClipTests`, `TransformAnimationComponentTests`, `AnimationXmlTests` — sampling, playback, component application, and XML parsing.
- **XML asset inheritance.** Any XML asset (prefab, sprite, particle effect, animation set, …) can declare a root `Base` attribute naming a same-type base asset, resolved relative to the inheriting asset's directory. The base is merged at load time via `XMLAsset`: derived attributes and leaf elements win, containers merge recursively, and repeated children (`<Property>`, `<Component>`) match by `Name`/`Type`. Chains inherit transitively; a mismatched root type, an inheritance cycle, or a base path escaping `Content/` throws at load time.

## Changed

- **`PanelComponent.BackgroundAsset`** documentation updated: borders select 9-slice drawing; zero borders keep the full-stretch behavior.
- **`AnimationComponent.Play`** now restarts the animation from its first frame instead of resuming mid-animation.
- **`AnimationComponent`** gained `Pause(name?)`, `SetLooping(name, looping)`, `IsPlaying(name)`, and `AnimationCompleted` / `FrameChanged` events forwarded from `AnimationState`.
- **`AnimationComponent.Update`** syncs the current animation's `Sprite` into the sibling `SpriteComponent` and applies per-animation flip from animation sets, so the two components can no longer render different assets.
- **Sprite scaling: `<Size>` replaced by `PixelsPerUnit`.** `SpriteData` XML no longer takes a `<Size>` block; world size is source pixels divided by `<PixelsPerUnit>` (Unity-style PPU, defaulting to 1 — native pixels are game units — when omitted or `<= 0`). `<Origin>` is now authored in source-pixel coordinates rather than draw-size coordinates. `Sprite.GetSize()` and `Sprite.GetOrigin()` return game units for both `texture2d` and spritesheet sources, and `texture2d` `GetSize()` now requires a loaded texture (the texture is the only pixel source). `Texture2DAsset.Width`/`Height` are now `virtual` so tests can report pixel dimensions without a graphics device. Existing sprite XMLs must migrate from `<Size>` to `<PixelsPerUnit>` (PPU = texture pixels / old draw size) and convert origins to source pixels.
