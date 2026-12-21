using System;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem;

/// <summary>
/// Tests for the entity-focused <see cref="CanvasComponent"/>: a marker on an entity
/// that makes it the root of a UI subtree. Position/scale come from the entity
/// transform; width/height are explicit world-space extents.
/// </summary>
public class CanvasComponentTests
{
    private sealed class TestEntity : Entity
    {
        public override void Update(GameTime gameTime) { }
        public override void Render(SpriteBatch spriteBatch) { }
    }

    // ===== Construction =====

    [Fact]
    public void Constructor_Default_IsScreenSpace()
    {
        var component = new CanvasComponent();

        Assert.True(component.IsScreenSpace);
    }

    [Fact]
    public void Constructor_WorldSpace_IsNotScreenSpace()
    {
        var component = new CanvasComponent(isScreenSpace: false);

        Assert.False(component.IsScreenSpace);
    }

    /// <summary>
    /// Regression test for the prefab/scene instantiation path. The loader creates components via
    /// Activator.CreateInstance(type) — a TRUE parameterless constructor is required; an
    /// optional-parameter-only constructor (e.g. "CanvasComponent(bool isScreenSpace = true)") does
    /// NOT count and made the loader silently skip creating every canvas, so nested labels failed
    /// with "No CanvasComponent found". This mirrors that exact reflection call.
    /// </summary>
    [Fact]
    public void Constructor_ViaReflection_UsesTrueParameterlessCtor()
    {
        var instance = Activator.CreateInstance(typeof(CanvasComponent));

        Assert.NotNull(instance);
        var component = (CanvasComponent)instance;
        Assert.True(component.IsScreenSpace);
    }

    [Fact]
    public void Width_Height_DefaultToZero()
    {
        var component = new CanvasComponent();

        Assert.Equal(0f, component.Width);
        Assert.Equal(0f, component.Height);
    }

    [Fact]
    public void GetCanvasSize_WorldSpace_UsesExplicitSize()
    {
        var component = new CanvasComponent(isScreenSpace: false) { Width = 200, Height = 100 };

        Assert.Equal((200f, 100f), component.GetCanvasSize());
    }

    // ===== Hierarchy lookup (FindCanvas / RequireCanvas) =====

    [Fact]
    public void FindCanvas_ReturnsOwnComponent_WhenPresent()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new CanvasComponent());

        Assert.Same(component, CanvasComponent.FindCanvas(entity));
    }

    [Fact]
    public void FindCanvas_ReturnsNearestAncestor_WhenNotOnEntity()
    {
        var root = new TestEntity();
        var child = new TestEntity();
        root.AddChild(child);
        var canvas = root.AddComponent(new CanvasComponent());

        Assert.Same(canvas, CanvasComponent.FindCanvas(child));
    }

    [Fact]
    public void FindCanvas_ReturnsNearest_WhenMultipleInHierarchy()
    {
        var root = new TestEntity();
        var child = new TestEntity();
        root.AddChild(child);
        root.AddComponent(new CanvasComponent());
        var childCanvas = child.AddComponent(new CanvasComponent());

        // The child's own canvas wins over the parent's.
        Assert.Same(childCanvas, CanvasComponent.FindCanvas(child));
    }

    [Fact]
    public void FindCanvas_ReturnsNull_WhenNoCanvasInHierarchy()
    {
        var entity = new TestEntity();

        Assert.Null(CanvasComponent.FindCanvas(entity));
    }

    [Fact]
    public void RequireCanvas_Throws_WhenNoCanvasInHierarchy()
    {
        var entity = new TestEntity();

        var ex = Assert.Throws<InvalidOperationException>(() => CanvasComponent.RequireCanvas(entity));
        Assert.Contains("CanvasComponent", ex.Message);
    }

    [Fact]
    public void RequireCanvas_ReturnsCanvas_WhenPresentOnAncestor()
    {
        var root = new TestEntity();
        var child = new TestEntity();
        root.AddChild(child);
        var canvas = root.AddComponent(new CanvasComponent());

        Assert.Same(canvas, CanvasComponent.RequireCanvas(child));
    }
}
