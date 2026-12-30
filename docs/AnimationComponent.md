# Animation Component

`AnimationComponent` drives one or more **named animations** on an entity. Each animation is an `AnimationState` backed by a unified `Sprite` (a `spritesheet` frame sequence). The component advances playing animations each frame and pushes the current frame into the entity's `SpriteComponent`.

It is a **pure controller**: it owns *which* frame is showing, but all **rendering and geometry** (drawing, `GetSize()`, `GetOrigin()`) live on the `SpriteComponent`. An entity that uses `AnimationComponent` **must** also attach a `SpriteComponent`.

It replaces the old pattern of hand-rolling an `AnimatedSprite` + `AnimationState` inside an entity and overriding `Update`/`Render`/`GetSize`. With `AnimationComponent` + `SpriteComponent`, an animated entity needs **no overrides** — the base `Entity` handles updating, rendering, and sizing.

> **Two animation systems.** Sprite-frame animation lives here (`AnimationComponent`). Keyframe animation of `localPosition` / `localRotation` / `localScale` — one clip driving several entities by path — lives in [`AnimationCurve`](#animationcurve), [`AnimationClip`](#animationclip), and [`AnimatorComponent`](#animatorcomponent) below. The older single-entity `TransformAnimationComponent` path is [legacy](#transform-animation-keyframes-legacy).

## Quick Start

An animated entity is a plain `GameObjectEntity` carrying a `SpriteComponent` and an
`AnimationComponent`. The component's declarative `SpriteAsset` + `AnimationName` properties load the
sprite through the `AssetManager` on attach, register it under `AnimationName`, and start playing it:

```xml
<Component Type="SpriteComponent">
    <Properties>
        <Property Name="Origin" Value="0.5,0.5" />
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

Or wire it up in code (no `Render`, `Update`, or `GetSize` overrides needed):

```csharp
var sprite = AssetManager.LoadAsset<Sprite>("character_anim_walk.xml");
AddComponent(new SpriteComponent(sprite));      // owns rendering + geometry
var animation = AddComponent(new AnimationComponent()); // pure controller
animation.AddAnimation("walk", sprite);
animation.Play("walk");
```

Either way, the base `Entity`:
- calls `AnimationComponent.Update` every frame (advances the animation and pushes the frame),
- renders the current frame via the `SpriteComponent`,
- resolves `GetSize()` / `GetOrigin()` through the `SpriteComponent`.

## API

| Member | Description |
|--------|-------------|
| `AddAnimation(name, sprite)` | Registers a named animation backed by a `Sprite`. |
| `Play(name)` | Plays the named animation **from its first frame** and pauses all others. Sets it as the current animation. |
| `Stop(name?)` | Stops one animation, or all when `name` is `null`. |
| `Pause(name?)` | Pauses one animation at its current frame, or all when `name` is `null`. |
| `SetLooping(name, looping)` | Sets whether the named animation loops at its last frame. |
| `SetSpeed(name, speed)` | Sets the playback speed multiplier for a named animation. |
| `IsPlaying(name)` | Whether the named animation is currently playing. |
| `GetAnimation(name)` | Returns the `AnimationState` for a named animation, or `null`. |
| `Animations` | The names of all registered animations. |
| `CurrentAnimation` | The name of the active animation (get/set). |
| `CurrentAnimationState` | The `AnimationState` of the current animation, or `null`. |
| `Sprite` | The `Sprite` backing the current animation, or `null`. |
| `SpriteAsset` | Declarative asset name loaded on attach and registered/played as `AnimationName`. Skipped when an animation is already registered under that name. |
| `AnimationName` | Name used to register and play the `SpriteAsset` animation (default `walk`). |
| `AnimationSetAsset` | Declarative `AnimationSetData` asset loaded on attach; registers every animation in the set (with its looping/speed/flip defaults) and plays `AnimationName` if present. Code-registered animations win on name collision. |
| `AnimationCompleted` | Event raised with the animation name when a non-looping animation reaches its last frame. |
| `FrameChanged` | Event raised with `(name, frameIndex)` whenever an animation advances to a new frame. |

### Switching Animations

```csharp
animation.AddAnimation("idle", idleSprite);
animation.AddAnimation("walk", walkSprite);

animation.Play("idle");   // start idle
// ...
animation.Play("walk");   // switch to walk (idle is paused)
```

### Playback Speed

```csharp
animation.SetSpeed("walk", 2f);   // play the walk animation at 2× speed
```

### Pause, Looping, and Events

```csharp
animation.Pause("walk");          // freeze at the current frame
animation.SetLooping("hit", false); // one-shot: stop on the last frame
animation.AnimationCompleted += (_, name) => Console.WriteLine($"{name} finished");
animation.FrameChanged += (_, args) => Console.WriteLine($"{args.Name} -> frame {args.Frame}");
```

## Animation Sets

An `AnimationSetData` XML file declares several named animations that share one sprite
sheet. Each entry points at its own `SpriteData` XML (a `Frames` sequence) and may carry
playback defaults — `Looping` (default `true`), `Speed` (default `1.0`), and `Flip`
(`horizontal`, `vertical`, `x`, `y`, comma-separated). Declare it on the component with
`AnimationSetAsset`; `AnimationName` selects which one starts playing:

```xml
<AnimationSetData xmlns="https://schemas.coreessentials.monogame/2025/animation">
  <Animation>
    <Name>idle</Name>
    <Sprite>Sprites/character_idle.xml</Sprite>
  </Animation>
  <Animation>
    <Name>walk</Name>
    <Sprite>Sprites/character_walk.xml</Sprite>
    <Speed>1.5</Speed>
  </Animation>
  <Animation>
    <Name>hit</Name>
    <Sprite>Sprites/character_hit.xml</Sprite>
    <Looping>false</Looping>
    <Flip>horizontal</Flip>
  </Animation>
</AnimationSetData>
```

```xml
<Component Type="AnimationComponent">
  <Properties>
    <Property Name="AnimationSetAsset" Value="Animations/character.xml" />
    <Property Name="AnimationName" Value="idle" />
  </Properties>
</Component>
```

While an animation with a `Flip` is current, the component applies it to the sibling
`SpriteComponent.Effects`. The component also syncs the current animation's `Sprite` into
the `SpriteComponent` each frame, so the two components never render different assets.

## Transform Animation (Keyframes) — Legacy

> **Legacy single-entity path — replaced by `AnimatorComponent` / `AnimationClip`.**
> Do not use this for new work; use an `AnimationClip` driven by `AnimatorComponent` below.

`AnimationComponent` only advances sprite frames. The legacy `TransformAnimationComponent`
with a `TransformClipData` XML file animates **one** entity's position, rotation, and scale
from a list of keyframes. Each keyframe has a `Time` and any subset of `Position`,
`Rotation`, and `Scale`. Between keyframes each channel is linearly interpolated; channels a
keyframe omits are not animated:

```xml
<TransformClipData xmlns="https://schemas.coreessentials.monogame/2025/transformclip">
  <Keyframe>
    <Time>0</Time>
    <Position><X>0</X><Y>0</Y></Position>
    <Scale><X>0.5</X><Y>0.5</Y></Scale>
  </Keyframe>
  <Keyframe>
    <Time>0.2</Time>
    <Position><X>100</X><Y>50</Y></Position>
    <Scale><X>1</X><Y>1</Y></Scale>
  </Keyframe>
</TransformClipData>
```

```xml
<Component Type="TransformAnimationComponent">
  <Properties>
    <Property Name="ClipAsset" Value="Animations/pop_in.xml" />
  </Properties>
</Component>
```

In code, build a `TransformClip` from `Keyframe`s and drive it with
`TransformAnimationComponent.SetClip(...)`, `Play()`, `Pause()`, `Stop()`,
`SetLooping(bool)`, and `SetSpeed(float)`. A non-looping clip raises `ClipCompleted`.
The pure sampling math lives in `TransformClip.Sample(time)` and playback state in
`TransformClipPlayer`, both testable without a graphics device.

## AnimationCurve

An `AnimationCurve` (`CoreEssentials.Assets`) is a one-dimensional set of sorted keyframes
(`CurveKeyframe`: `Time`, `Value`, `InTangent`, `OutTangent`). Between keys it evaluates with
cubic Hermite interpolation shaped by the tangents. Curves are pure math: no playback
state, no entities. Each track of an `AnimationClip` owns one curve for one property.

### Tangents and tangent modes

Each keyframe has an in-tangent (entering) and an out-tangent (leaving), and each side has a
`TangentMode`:

| Mode | Behavior |
|------|----------|
| `Linear` | Hermite segment using the keyframe's tangent values. |
| `Constant` | Hold the keyframe's value until the next keyframe (step). |
| `Smooth` | Hermite segment using tangents equalized by `SmoothTangents`. |

A curve with fewer than two keys is constant at the first key's value (or `0` when empty).

### Wrap modes

`PreWrapMode` and `PostWrapMode` control behavior outside the keyed range:

- `Once` / `ClampForever` — clamp to the first or last key value.
- `Loop` — repeat the keyed range.
- `PingPong` — play the range forward, then backward, repeating.

`AnimationClip` applies its own `WrapMode` to every track when sampling.

### API and factories

| Member | Description |
|--------|-------------|
| `Evaluate(time)` / `Evaluate(time, pre, post)` | Sample the curve (using the wrap modes when out of range). |
| `AddKey(...)` | Add (or replace at the same time) a keyframe, keeping keys sorted. |
| `MoveKey(index, time, value)` | Move a keyframe and re-sort. |
| `RemoveKey(index)`, `ClearKeys()` | Remove one key / all keys. |
| `SetKeys(keys)`, `CopyFrom(other)` | Replace keys (copied, sorted) / copy keys + wrap modes. |
| `SmoothTangents()` / `SmoothTangents(index)` | Equalize in/out tangents to the average neighboring slope. |
| `Linear(startTime, startValue, endTime, endValue)` | Straight two-key curve. |
| `EaseInOut(startTime, startValue, endTime, endValue)` | Two-key curve with flat ends. |
| `Constant(startTime, endTime, value)` | Two-key hold at `value`. |

```csharp
var curve = AnimationCurve.EaseInOut(0f, 0f, 0.35f, -24f);
curve.AddKey(0.15f, -18f, outTangent: -160f, outTangentMode: TangentMode.Smooth);
curve.PostWrapMode = WrapMode.Loop;
float value = curve.Evaluate(0.1f); // Hermite-interpolated, wrapped per PostWrapMode
```

## AnimationClip

An `AnimationClip` is a set of per-property **tracks** plus `AnimationEvent`s, sampled purely
by time. Tracks bind by relative path and property — one clip can move several rig parts —
and `Sample(time)` returns `TrackSample`s (path, property, value) without touching entities.

### Tracks and supported properties

A track is a path, a property, and an `AnimationCurve`. Paths resolve against the owner
entity's `Children` subtree by child `Entity.Id` (first match); `""` is the owner itself,
`"Arm"` a direct child, `"Arm/Flash"` nested. Supported properties:

| Property | Meaning |
|----------|---------|
| `localPosition.x`, `localPosition.y` | Local position components (radians-free, world offset via parent). |
| `localRotation` | Local rotation in radians. |
| `localScale.x`, `localScale.y` | Local scale components. |

A clip has `Name`, `FrameRate` (default 30; metadata only), `Length` (explicit, or falling
back to the maximum key time), and `WrapMode` (`Once` default) applied to every track by
`Sample`. `Events` are kept sorted by time with `AddEvent`.

### XML (`AnimationClipData`, via `AnimationClipAsset`)

Loaded through `AssetManager.LoadAsset<AnimationClipAsset>(...)` (`Clip` property); state
clips are loaded this way by `AnimatorComponent` through the controller's `Clip` paths.

```xml
<AnimationClipData xmlns="https://schemas.coreessentials.monogame/2025/animationclip">
  <Name>arm_recoil</Name>
  <FrameRate>30</FrameRate>
  <Length>0.35</Length>
  <WrapMode>Once</WrapMode>
  <Track>
    <Path>Arm</Path>
    <Property>localPosition.x</Property>
    <Key><Time>0</Time><Value>0</Value><InTangent>0</InTangent><OutTangent>-160</OutTangent><OutTangentMode>Smooth</OutTangentMode></Key>
    <Key><Time>0.15</Time><Value>-24</Value></Key>
  </Track>
  <Track>
    <Path></Path>
    <Property>localRotation</Property>
    <Key><Time>0</Time><Value>0</Value></Key>
    <Key><Time>0.35</Time><Value>0.2</Value></Key>
  </Track>
  <Event>
    <Time>0.05</Time>
    <FunctionName>OnMuzzleFlash</FunctionName>
    <FloatParameter>1</FloatParameter>
  </Event>
</AnimationClipData>
```

`Key` elements accept `Time`, `Value`, `InTangent`, `OutTangent`, `InTangentMode`, and
`OutTangentMode` (defaults: tangents `0`, modes `Linear`). The `http://` namespace alias
is accepted for existing files.

In code, build clips with `AnimationTrack(path, property, curve)` and `AnimationClip` /
`AddTrack` / `AddEvent`, then play them directly with `AnimationClipPlayer` (`Play`,
`Pause`, `Stop`, `Reset`, `SetTime`, `SampleAnimation`, `NormalizedTime`, loop wrap from
`WrapMode`) or install them into an `AnimatorComponent` with `RegisterStateClip`.

> **Scope:** `AnimationClip` has no layers, blend trees, or sprite-frame tracks.
> Sprite-frame states stay with `AnimationComponent` / `AnimationSetAsset`.

## AnimationEvent

An `AnimationEvent` is plain data fired when playback crosses its time: a `Time`, a
`FunctionName`, and optional parameters — `FloatParameter`, `IntParameter`,
`StringParameter`, each with a `Has*Parameter` flag so unset parameters are
distinguishable.

Events are **names, not reflection**: `AnimationClipPlayer` raises
`EventHandler<AnimationEvent> AnimationEventFired`; `AnimatorComponent` re-forwards it as
its own `AnimationEventFired` (including during crossfade). No method is resolved by name —
consumers dispatch on `FunctionName` in their handler and read the parameters:

```csharp
animator.AnimationEventFired += (_, e) =>
{
    if (e.FunctionName == "OnMuzzleFlash")
        SpawnFlash(e.HasFloatParameter ? e.FloatParameter : 1f);
};
```

## AnimatorComponent

`AnimatorComponent` drives an `AnimatorControllerAsset`: typed parameters gate transitions
between states, each state backed by an `AnimationClip` played by an `AnimationClipPlayer`
and bound by path (see [AnimationClip](#animationclip)). It only applies
`localPosition` / `localRotation` / `localScale` tracks; sprite-frame states stay with
`AnimationComponent`.

### Declarative setup

Set `ControllerAsset` (loaded on `OnAttach`) and `PlayOnAttach` (default `true`; enters the
default state — first `IsDefault`, else first declared). `AnimatorComponent` is registered
with the `EntitySerializer` as `"AnimatorComponent"`, next to `"AnimationComponent"`:

```xml
<Component Type="AnimatorComponent">
  <Properties>
    <Property Name="ControllerAsset" Value="Animations/character.xml" />
    <Property Name="PlayOnAttach" Value="true" />
  </Properties>
</Component>
```

### Controller XML (`AnimatorControllerData`)

Parameters, states, and transitions. Parameter types: `bool`, `int`, `float`, `trigger`
(defaults via `DefaultValue`). State `Looping`/`Speed` override the clip's wrap/speed when
present. Transitions fire when all conditions hold and, when `HasExitTime` is set, the
current clip's normalized time reaches `ExitTime`; `Duration` crossfades to the target.
Condition operators: `==`, `!=`, `>`, `<`, `>=`, `<=`, `true`, `false`, `any`.

```xml
<AnimatorControllerData xmlns="https://schemas.coreessentials.monogame/2025/animatorcontroller">
  <Parameter><Name>IsGrounded</Name><Type>bool</Type><DefaultValue>true</DefaultValue></Parameter>
  <Parameter><Name>Speed</Name><Type>float</Type><DefaultValue>0</DefaultValue></Parameter>
  <Parameter><Name>Attack</Name><Type>trigger</Type></Parameter>

  <State><Name>Idle</Name><Clip>Animations/idle.xml</Clip><IsDefault>true</IsDefault></State>
  <State><Name>Run</Name><Clip>Animations/run.xml</Clip><Looping>true</Looping></State>
  <State><Name>Attack</Name><Clip>Animations/attack.xml</Clip></State>

  <Transition>
    <From>Idle</From><To>Run</To><Duration>0.15</Duration>
    <Condition><Parameter>Speed</Parameter><Operator>&gt;</Operator><Value>0.1</Value></Condition>
  </Transition>
  <Transition>
    <From>Idle</From><To>Attack</To><HasExitTime>true</HasExitTime><ExitTime>0.9</ExitTime>
    <Condition><Parameter>Attack</Parameter><Operator>any</Operator></Condition>
  </Transition>
</AnimatorControllerData>
```

### C# API

| Member | Description |
|--------|-------------|
| `SetBool(name, value)`, `SetInteger(name, value)`, `SetFloat(name, value)` | Set typed parameters (throws when missing or wrong type). |
| `SetTrigger(name)` / `ResetTrigger(name)` | Set / clear a trigger; a set trigger stays until a transition consumes it or `ResetTrigger`. |
| `GetBool` / `GetInteger` / `GetFloat` / `GetTriggerState` | Read current values. |
| `HasParameter(name)`, `HasState(name)` | Existence checks. |
| `Play(stateName, fadeDuration = 0)` | Enter a state; positive fade crossfades. |
| `CrossFade(stateName, duration)` | Alias for `Play(stateName, duration)`. |
| `Pause()` / `Stop()` | Pause / stop current (and outgoing during crossfade) players. |
| `GetCurrentAnimatorStateInfo()` | Snapshot: `StateName`/`ShortStateName`, `NormalizedTime`, `Length`, `Loop`, `Speed`. |
| `IsPlaying(name)` | Whether the named state is current and playing. |
| `ControllerAsset`, `PlayOnAttach`, `Controller`, `CurrentStateName`, `CurrentPlayer` | Declarative / inspection surface. |
| `SetController(controller)`, `RegisterStateClip(stateName, clip)` / `SetStateClip` | Install a code-built controller or override a state's clip (bypasses `AssetManager`). |
| `AnimationEventFired`, `ClipCompleted`, `StateChanged` | Events re-forwarded / raised on entry. |

```csharp
var animator = AddComponent(new AnimatorComponent());
animator.ControllerAsset = "Animations/character.xml";

animator.SetFloat("Speed", 1.2f);       // Idle -> Run (crossfades 0.15s)
animator.SetTrigger("Attack");          // Idle -> Attack once exit time is reached
animator.ResetTrigger("Attack");        // cancel a pending trigger
animator.CrossFade("Attack", 0.2f);     // force a state with a crossfade

var info = animator.GetCurrentAnimatorStateInfo();
Console.WriteLine($"{info.StateName} at {info.NormalizedTime:0.00} (loop={info.Loop})");
```

Transitions are evaluated only while playing; unknown paths are skipped silently.
Out-of-range or unknown states/parameters throw (`KeyNotFoundException` / `ArgumentException`).

## How It Renders

`AnimationComponent` never draws itself. `AnimationComponent.Update` writes the current frame into `SpriteComponent.AnimationFrame`, and the `SpriteComponent` (the sole `IDrawableComponent`) draws it. This keeps a single render path and enables instanced rendering.

```csharp
// Animated entity: SpriteComponent renders, AnimationComponent drives the frames.
AddComponent(new SpriteComponent(sprite));
var animation = AddComponent(new AnimationComponent());
animation.AddAnimation("walk", sprite);
animation.Play("walk");
```

`AnimatorComponent` never draws either — it writes sampled local transforms into the owner
subtree each frame; rendering stays on each entity's `SpriteComponent`.

## Entity Sizing

The base `Entity.GetSize()` / `Entity.GetOrigin()` resolve from the entity's `SpriteComponent` (the single source of truth for geometry). So an animated entity reports its current frame size/origin × `Scale` with no override.

```csharp
entity.Scale = new Vector2(2, 2);
// A 32×32 animation frame → entity.GetSize() returns (64, 64)
```

## Serialization

`AnimationComponent` does **not** serialize itself. If a game needs to persist animation
state, its save component reads the public surface — `Animations`, `CurrentAnimation`, and
per-animation speed via `GetAnimation(name)` — and writes exactly what it needs. On restore,
sprite assets are reloaded in `OnAttach` (after the component is attached to the entity), so
the component works with XML entity/scene loading.

```xml
<Component Type="AnimationComponent">
  <Properties>
    <Property Name="CurrentAnimation" Value="walk" />
  </Properties>
</Component>
```

> **Note:** `AnimationComponent` and `AnimatorComponent` are registered with the
> `EntitySerializer` as `"AnimationComponent"` and `"AnimatorComponent"`, so they can be
> declared in entity/scene XML like any other built-in component. Animator state is not
> serialized either: on restore the controller reloads and re-plays from its defaults.

## Related

- [Sprite System](SpriteSystem.md) — the unified `Sprite` asset the component animates.
- [Entity System](EntitySystem.md) — components and the base `Entity` lifecycle.
- [Entity Hierarchy](EntityHierarchy.md) — the `Children` subtree track paths resolve against.
