# Changelog: v0.23.1

Patch release fixing issues #137–#141. Changes since `v0.23.0`.

## Fixed

- **#137 — Component `Scale` silently dropped from XML.** `LabelComponent.Scale` and
  `ButtonComponent.Scale` are now settable and forward to the owning entity's transform,
  so XML `<Property Name="Scale" ... />` applies. `EntityPrefabLoader.ApplyProperties`
  now logs a warning for unknown, non-writable, or unparseable component properties
  instead of silently skipping them.
- **#138 — `ButtonComponent` sizing.** Added settable `Width` / `Height` (positive value
  fixes the plate size; `0` or less restores text-plus-padding sizing) and `PaddingX` /
  `PaddingY` (also `Padding` as a `Vector2`), defaulting to the previous 8/4 padding and
  32×20 minimum. Canvas alignment now uses the plate size.
- **#139 — `ButtonComponent` text styling.** Added `TextColor` (default white) and
  `Opacity` (default 1.0), mirroring `LabelComponent`; text draws as `TextColor * Opacity`.
- **#140 — XML namespace `http://` → `https://`.** Asset XML namespaces changed from
  `http://schemas.coreessentials.monogame/2025/...` to `https://...` in v0.23.0 without a
  note. Both namespaces are now accepted on load for sprite, spritesheet, and audio
  assets; new content should use `https://`.
- **#141 — Web audio autoplay.** Added `AudioManager.ResumeOnFirstGesture` (off by
  default): the first mouse press resumes all paused instances and raises
  `FirstGestureDetected`. `AudioSourceComponent.ResumeOnFirstGesture` (default `true`)
  resumes its source on that event. `NotifyFirstGesture()` / `ResetFirstGestureDetection()`
  allow manual wiring. See [AudioSystem](../docs/AudioSystem.md).

## Changed

- **GUI docs** updated: `docs/GUIComponents.md` documents settable `Scale`, button
  `Width`/`Height`/`Padding`/`TextColor`/`Opacity`, and the prefab-property warnings.
