using System;
using System.Collections.Generic;
using System.Reflection;
using CoreEssentials.GameSystems;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.Physics.Engines.Aether;
using CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.SceneManagement;

/// <summary>
/// Regression tests for <see cref="CoreEssentials.Scenes.Scene.Unload"/> disposal order.
/// Game systems must be disposed in reverse registration order (teardown mirrors setup):
/// the <see cref="EntitySystem"/> destroys entities — letting <c>RigidbodyComponent.OnDetach</c>
/// clean up against the physics world — before <see cref="PhysicsEngine"/> clears that world.
/// Disposing in registration order crashed PhysicsEntityScene transitions with a
/// NullReferenceException inside Aether's <c>Body.Remove</c>.
/// </summary>
public class SceneUnloadOrderTests
{
    private abstract class RecordingSystem : GameSystem, IDisposable
    {
        public static readonly List<string> DisposeOrder = new();

        protected RecordingSystem(string name)
        {
            Name = name;
        }

        public string Name { get; }

        public void Dispose() => DisposeOrder.Add(Name);
    }

    // Distinct types: Scene._gameSystems is keyed by Type.
    private sealed class FirstSystem : RecordingSystem { public FirstSystem() : base("first") { } }
    private sealed class SecondSystem : RecordingSystem { public SecondSystem() : base("second") { } }
    private sealed class ThirdSystem : RecordingSystem { public ThirdSystem() : base("third") { } }

    private static void Register(SceneWrapper scene, GameSystem system)
    {
        var field = typeof(CoreEssentials.Scenes.Scene).GetField("_gameSystems",
            BindingFlags.NonPublic | BindingFlags.Instance)!;
        var dict = (Dictionary<Type, GameSystem>)field.GetValue(scene)!;
        dict.Add(system.GetType(), system);
    }

    [Fact]
    public void Unload_DisposesGameSystemsInReverseRegistrationOrder()
    {
        var scene = new SceneWrapper();
        Register(scene, new FirstSystem());
        Register(scene, new SecondSystem());
        Register(scene, new ThirdSystem());

        RecordingSystem.DisposeOrder.Clear();
        scene.Unload();

        Assert.Equal(new[] { "third", "second", "first" }, RecordingSystem.DisposeOrder);
    }

    [Fact]
    public void Unload_WithPhysicsAndEntitySystems_DoesNotThrow()
    {
        var scene = new SceneWrapper();
        scene.SetSceneManager(new CoreEssentials.Scenes.SceneManager());

        // Registration order matches PhysicsEntityScene.xml: PhysicsEngine first.
        var physics = new PhysicsEngine(Vector2.Zero);
        var entitySystem = new EntitySystem();
        Register(scene, physics);
        Register(scene, entitySystem);
        entitySystem.SetScene(scene);

        var entity = entitySystem.CreateEntity<TestEntity>();
        entity.Position = new Vector2(100, 100);
        entity.AddComponent(new CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn.RigidbodyComponent(
            CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn.RigidbodyType.Dynamic));
        entity.AddComponent(new CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn.ColliderComponent
        {
            ShapeType = CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn.ColliderShapeType.Circle,
            Radius = 10f,
        });

        Exception ex = Record.Exception(() => scene.Unload());

        Assert.Null(ex);
    }

    [Fact]
    public void CarryPersistentEntities_DedupesSameId_AcrossTransitions()
    {
        // Regression: every transition reloads the loading screen, which re-creates the
        // persist-tagged navButtons shell under the same Id. Carrying both the staged old
        // instance and the fresh one adopted two copies, so one click fired NextScene
        // twice (10 log lines after ~9 transitions). Only the freshest instance may be
        // adopted; the superseded one must be destroyed.
        var manager = new CoreEssentials.Scenes.SceneManager();

        // First transition: outgoing scene carries navButtons (instance A).
        var firstScene = new SceneWrapper();
        var firstSystem = new EntitySystem();
        Register(firstScene, firstSystem);
        firstSystem.SetScene(firstScene);
        var instanceA = firstSystem.CreateEntity<TestEntity>();
        instanceA.SetId("navButtons");
        instanceA.SetTag("persist");

        // Second transition: the loading screen re-creates navButtons (instance B, same Id).
        var loadingScene = new SceneWrapper();
        var loadingSystem = new EntitySystem();
        Register(loadingScene, loadingSystem);
        loadingSystem.SetScene(loadingScene);
        var instanceB = loadingSystem.CreateEntity<TestEntity>();
        instanceB.SetId("navButtons");
        instanceB.SetTag("persist");

        var targetScene = new SceneWrapper();
        var targetSystem = new EntitySystem();
        Register(targetScene, targetSystem);
        targetSystem.SetScene(targetScene);

        // Drive the private carry/adopt pair the way RunTransition does.
        var carry = typeof(CoreEssentials.Scenes.SceneManager).GetMethod("CarryPersistentEntities",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var adopt = typeof(CoreEssentials.Scenes.SceneManager).GetMethod("AdoptCarriedEntities",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

        carry.Invoke(manager, new object?[] { firstScene });
        carry.Invoke(manager, new object?[] { loadingScene });
        adopt.Invoke(manager, new object?[] { targetScene });

        var entities = targetSystem.GetEntities();
        Assert.Single(entities);
        Assert.Same(instanceB, entities[0]);
        Assert.True(instanceA.Destroyed);
    }

    private sealed class TestEntity : Entity
    {
        public override void Update(GameTime gameTime) { }
        public override void Render(Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch) { }
    }
}
