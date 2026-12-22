# CoreEssentials-MonoGame Framework Documentation

## Overview

CoreEssentials-MonoGame is a comprehensive framework built on top of MonoGame that provides essential building blocks for game development. Designed to accelerate game development by providing ready-to-use systems for common game development challenges.

**Version:** 0.20.0  
**Author:** Michael Mena  
**Repository:** [https://github.com/LeoTheLegion/core-essentials-monogame](https://github.com/LeoTheLegion/core-essentials-monogame)

## Key Features

- **Scene Management**: Easily manage and transition between game scenes
- **Entity System**: Object-oriented entity management for game objects
- **Physics Integration**: Built-in physics using Aether.Physics2D
- **Coroutine System**: Manage sequence-based operations and time-dependent tasks
- **Input Handling**: Simplified input detection and event handling
- **Audio Management**: Play, pause, and manage sound effects and music
- **Debugging Tools**: In-game console, logging, and physics visualization
- **GUI System**: Entity-focused GUI components (labels, buttons, panels, grids) drawn with MonoGame `SpriteFont` — no widget engine
- **Declarative XML Scenes**: Entities, components, references and event-to-command wiring defined entirely in XML, with custom components discovered by name — no registration code required
- **XML Documentation**: IntelliSense support for easier API usage

## Getting Started

### Installation

CoreEssentials is available as a NuGet package:

```bash
dotnet add package CoreEssentials-MonoGame
```

### Basic Usage

A minimal MonoGame project using CoreEssentials:

```csharp
using CoreEssentials;
using Microsoft.Xna.Framework;

namespace YourGame
{
    public class Game1 : MainGame
    {
        public Game1() : base() 
        { 
            // Configuration can be done here
        }

        protected override void Initialize()
        {
            base.Initialize();
            // Load your initial scene
            SceneManager.LoadScene(new YourGameScene());
        }
    }
}
```

## Core Concepts

- [Scene Management](./SceneManagement.md)
  - [Scene-as-Data](./SceneAsData.md)
  - [Scene-Persistent Entities](./PersistentEntities.md)
- [Entity System](./EntitySystem.md)
  - [Entity Tags](./EntityTags.md)
  - [Entity Query API](./EntityQueryAPI.md)
  - [Entity Pooling](./EntityPooling.md)
  - [Entity Hierarchy](./EntityHierarchy.md)
  - [Spatial Partitioning](./SpatialPartitioning.md)
  - [Entity Lifecycle](./EntityLifecycle.md)
  - [Prefabs](./Prefabs.md)
  - [XML Entity Definitions](./XMLEntityDefinitions.md)
  - [SendMessage (Scene-Wide Messaging)](./SendMessage.md)
  - [Event System (Deprecated)](./EventSystem.md)
  - [Animation Component](./AnimationComponent.md)
  - [Z-Order Render Layers](./ZOrderRenderLayers.md)
- [Sprite System](./SpriteSystem.md)
  - [Sprite Scaling](./SpriteScaling.md)
- [Render Pipeline (Pre / Process / Post Passes & Effects)](./RenderPipeline.md)
  - [Shader Uniforms (Effect "Vars" from XML & Components)](./ShaderUniforms.md)
  - [Lighting Roadmap (Design Note — Planned)](./LightingRoadmap.md)
- [Physics System](./PhysicsSystem.md)
  - [Collision Groups & Filtering](./CollisionGroups.md)
  - [Physics Transform Sync](./PhysicsTransformSync.md)
- [Entity GUI](./EntityGUI.md)
- [Web (WebGL2 / WASM)](./WebGL2.md)
- [.NET 10 Port and CodeQL Hardening](./Net10AndCodeQL.md)
- [Coroutines](./Coroutines.md)
- [Input Handling](./InputHandling.md)
- [Audio System](./AudioSystem.md)
  - [Audio Components (Per-Entity Sources & Listener)](./AudioComponents.md)
- [Debugging Tools](./DebuggingTools.md)
- [XML Documentation](./XMLDocumentation.md)

## Playground Examples

The Playground is split into a shared library plus two deployment heads:

- **CoreEssentials.Playground** (`net10.0` library): demo components and the shared `Content/` sources (scenes, templates, sprites, audio, effects, fonts).
- **CoreEssentials.Playground.Desktop** (`net10.0-windows` exe): WindowsDX head; run it with `dotnet run --project CoreEssentials.Playground.Desktop` (or `./scripts/run-all-scenes.ps1` to smoke-run every scene).
- **CoreEssentials.Playground.Web** (`net10.0` `browser-wasm` exe): WebGL2 head; publish with `./scripts/publish-web.ps1` and serve `wwwroot` (see [WebGL2.md](./WebGL2.md)).

Scenes (startup scene is the first `<GameScenes>` entry in `scenes.xml`):

- **RenderPipelineDemoScene**: per-sprite `Glow`/`GlowHalo` effects + vignette post pass
- **GuiAnchorDemo**: anchored labels/buttons with `SpriteFont` text
- **CharacterScene**: sprite animation, character movement, and audio management
- **PhysicsEntityScene**: physics interactions with multiple entities and collision detection

## License

This project is licensed under the terms specified in the repository.