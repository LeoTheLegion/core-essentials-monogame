using System;
using System.Linq;
using System.Reflection;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using CoreEssentials.Assets;
using CoreEssentials.Tests;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPSystem.Components;

public class ParticleSystemComponentTests
{
    private static ParticleSystemComponent MakeComponent(
        int burstCount = 8, float lifetimeMin = 0.3f, float lifetimeMax = 0.3f,
        float speedMin = 100f, float speedMax = 100f, float spread = 360f,
        float direction = 0f, float gravity = 0f, float drag = 0f,
        float startSize = 12f, float endSize = 0f, bool autoEmit = true,
        bool selfDestruct = true)
    {
        var effect = new ParticleEffect("shatter.xml")
        {
            TestData = new ParticleEffectDataXml
            {
                MaxParticles = 64, BurstCount = burstCount,
                LifetimeMin = lifetimeMin, LifetimeMax = lifetimeMax,
                SpeedMin = speedMin, SpeedMax = speedMax,
                SpreadDegrees = spread, DirectionDegrees = direction,
                Gravity = gravity, Drag = drag,
                StartSize = startSize, EndSize = endSize,
                StartColor = "255,255,255", EndColor = "255,255,255,0",
            },
        };
        return new ParticleSystemComponent
        {
            Effect = effect,
            AutoEmitOnAttach = autoEmit,
            SelfDestructWhenDone = selfDestruct,
        };
    }

    private static (GameObjectEntity Owner, ParticleSystemComponent Component) Attach(ParticleSystemComponent component)
    {
        var owner = new GameObjectEntity();
        owner.Position = new Vector2(100f, 100f);
        owner.AddComponent(component);
        return (owner, component);
    }

    private static GameTime Seconds(float seconds) => new(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

    [Fact]
    public void AutoEmitOnAttach_LiveCountMatchesBurst()
    {
        var (_, component) = Attach(MakeComponent(burstCount: 8));

        Assert.Equal(8, component.LiveCount);
    }

    [Fact]
    public void EmitBurst_UsesEffectBurstCountByDefault()
    {
        var (_, component) = Attach(MakeComponent(burstCount: 5, autoEmit: false));
        component.EmitBurst();

        Assert.Equal(5, component.LiveCount);
    }

    [Fact]
    public void EmitBurst_RespectsPoolCapacity()
    {
        var (_, component) = Attach(MakeComponent(burstCount: 10, autoEmit: false));
        component.EmitBurst(100);

        Assert.Equal(64, component.LiveCount);
    }

    [Fact]
    public void Update_Gravity_PullsParticlesDown()
    {
        var (_, component) = Attach(MakeComponent(burstCount: 1, spread: 0f, direction: 0f, speedMin: 0f, speedMax: 0f, gravity: 100f));

        component.Update(Seconds(0.1f));

        var particle = component.TestParticleAt(0);
        Assert.Equal(0f, particle.Velocity.X);
        Assert.Equal(10f, particle.Velocity.Y);
        // Semi-implicit Euler: position advances by the updated velocity over the step.
        Assert.Equal(101f, particle.Position.Y);
    }

    [Fact]
    public void Update_Drag_DecaysVelocity()
    {
        var (_, component) = Attach(MakeComponent(burstCount: 1, spread: 0f, direction: 0f, speedMin: 100f, speedMax: 100f, drag: 2f));
        float before = component.TestParticleAt(0).Velocity.X;

        component.Update(Seconds(0.1f));

        float after = component.TestParticleAt(0).Velocity.X;
        Assert.True(after < before);
        Assert.True(after > 0f);
    }

    [Fact]
    public void Update_PastLifetime_KillsParticles_AndSelfDestructs()
    {
        var (owner, _) = Attach(MakeComponent(burstCount: 3, lifetimeMin: 0.1f, lifetimeMax: 0.1f));

        owner.GetComponent<ParticleSystemComponent>().Update(Seconds(0.15f));

        var component = owner.GetComponent<ParticleSystemComponent>();
        Assert.Equal(0, component.LiveCount);
        Assert.True(owner.Destroyed);
    }

    [Fact]
    public void Update_ContinuousEmission_EmitsByRate()
    {
        var component = MakeComponent(burstCount: 1, lifetimeMin: 10f, lifetimeMax: 10f, autoEmit: false);
        component.EmitPerSecond = 10f;
        var (_, _) = Attach(component);

        component.Update(Seconds(0.5f));

        Assert.Equal(5, component.LiveCount);
    }

    [Fact]
    public void OnAttach_LoadFailure_IsSwallowedAndRemainsIdle()
    {
        AssetManager.Init(new MockContentManager());
        var component = new ParticleSystemComponent
        {
            EffectAsset = "Particles/missing.xml",
            AutoEmitOnAttach = false,
        };

        var (owner, _) = Attach(component);

        Assert.Null(component.Effect);
        Assert.Equal(0, component.LiveCount);
        Assert.False(owner.Destroyed);
    }

    [Fact]
    public void OnAttach_WithTexture_RegistersBatch_ZLayer_AndShaderComponent()
    {
        var component = MakeComponent(burstCount: 0, autoEmit: false);
        component.ZLayer = 7;
        component.Effect!.TestTexture = FakeTextureAsset("Particles/shard");

        var (owner, _) = Attach(component);

        Assert.Same(component.Effect.TestTexture, owner.BatchTexture);
        Assert.Equal(7, owner.GetZLayer());
        Assert.True(owner.TryGetComponent<ShaderComponent>(out _));
    }

    [Fact]
    public void OnAttach_DoesNotDuplicateExistingShaderComponent()
    {
        var component = MakeComponent(burstCount: 0, autoEmit: false);
        var owner = new GameObjectEntity();
        owner.AddComponent(new ShaderComponent());

        owner.AddComponent(component);

        Assert.Single(owner.Components.OfType<ShaderComponent>());
    }

    [Fact]
    public void EmitBurst_WithoutEffect_DoesNothing()
    {
        var component = new ParticleSystemComponent { AutoEmitOnAttach = false };
        var (_, _) = Attach(component);

        component.EmitBurst(5);

        Assert.Equal(0, component.LiveCount);
    }

    [Fact]
    public void Update_WithoutEffect_DoesNothing()
    {
        var component = new ParticleSystemComponent { AutoEmitOnAttach = false };
        var (owner, _) = Attach(component);

        component.Update(Seconds(0.1f));

        Assert.False(owner.Destroyed);
    }

    [Fact]
    public void Update_NoLiveParticles_AndSelfDestruct_DestroysOwner()
    {
        var component = MakeComponent(burstCount: 1, autoEmit: false);
        var (owner, _) = Attach(component);

        component.Update(Seconds(0.1f));

        Assert.True(owner.Destroyed);
    }

    [Fact]
    public void Draw_WithoutTexture_ReturnsImmediately()
    {
        var (_, component) = Attach(MakeComponent(burstCount: 1));

        component.Draw(null!);
    }

    [Fact]
    public void Draw_WithTexture_ButNoLiveParticles_ReturnsImmediately()
    {
        var component = MakeComponent(burstCount: 0, autoEmit: false);
        component.Effect!.TestTexture = FakeTextureAsset("Particles/shard");
        var (_, _) = Attach(component);

        component.Draw(null!);
    }

    private static Texture2DAsset FakeTextureAsset(string name)
    {
        var texture = new Texture2DAsset(name);
        typeof(Texture2DAsset).GetField("_texture2D", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(texture, FakeTexture2D.Instance);
        return texture;
    }
}
