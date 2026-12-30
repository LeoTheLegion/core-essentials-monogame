# Changelog: v0.24.0

Minor release adding Unity-style 9-slice scaling to `PanelComponent`. Changes since `v0.23.2`.

## Added

- **9-slice panel backgrounds.** `PanelComponent` now draws its `BackgroundAsset` as nine regions when any of `BorderLeft`, `BorderRight`, `BorderTop` or `BorderBottom` is set: corners are drawn once at natural size, edges and center stretch to fill the remaining space, or repeat at natural size when `TileEdges` is set (the last tile is clipped to the remaining space). Borders are clamped to half the texture size so opposite borders never overlap. With all borders at zero the previous full-stretch behavior is unchanged.
- **`IGuiDrawTarget.DrawTextureRegion`** — draws a sub-rectangle of a texture into a destination rectangle, tinted. Implemented by `SpriteBatchGuiDrawTarget` and the test `RecordingDrawTarget`.
- **Tests** `GridPanelComponentTests` — five cases covering stretched regions, tiled edges with clipped last tile, border clamping, destination smaller than borders, and zero borders on one axis.

## Changed

- **`PanelComponent.BackgroundAsset`** documentation updated: borders select 9-slice drawing; zero borders keep the full-stretch behavior.
