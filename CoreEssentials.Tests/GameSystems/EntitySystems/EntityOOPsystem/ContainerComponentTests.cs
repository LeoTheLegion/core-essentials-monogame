using System;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem;

/// <summary>
/// Tests for <see cref="ContainerComponent"/>: toggling visibility activates or
/// deactivates the owning entity and its whole subtree.
/// </summary>
public class ContainerComponentTests
{
    private sealed class TestEntity : Entity
    {
        public override void Update(GameTime gameTime) { }
        public override void Render(SpriteBatch spriteBatch) { }
    }

    [Fact]
    public void Constructor_Default_IsVisible()
    {
        var component = new ContainerComponent();

        Assert.True(component.Visible);
    }

    [Fact]
    public void Constructor_ViaReflection_UsesTrueParameterlessCtor()
    {
        var instance = Activator.CreateInstance(typeof(ContainerComponent));

        Assert.NotNull(instance);
        Assert.True(((ContainerComponent)instance).Visible);
    }

    [Fact]
    public void Hide_DeactivatesOwnerAndChildren()
    {
        var root = new TestEntity();
        var child = new TestEntity();
        root.AddChild(child);
        var container = root.AddComponent(new ContainerComponent());

        container.Hide();

        Assert.False(container.Visible);
        Assert.False(root.GetActive());
        Assert.False(child.GetActive());
    }

    [Fact]
    public void Show_ReactivatesOwnerAndChildren()
    {
        var root = new TestEntity();
        var child = new TestEntity();
        root.AddChild(child);
        var container = root.AddComponent(new ContainerComponent());

        container.Hide();
        container.Show();

        Assert.True(container.Visible);
        Assert.True(root.GetActive());
        Assert.True(child.GetActive());
    }

    [Fact]
    public void VisibleSetter_TogglesSubtree()
    {
        var root = new TestEntity();
        var child = new TestEntity();
        root.AddChild(child);
        var container = root.AddComponent(new ContainerComponent());

        container.Visible = false;
        Assert.False(root.GetActive());
        Assert.False(child.GetActive());

        container.Visible = true;
        Assert.True(root.GetActive());
        Assert.True(child.GetActive());
    }

    [Fact]
    public void Hide_DeactivatesNestedGrandchildren()
    {
        var root = new TestEntity();
        var child = new TestEntity();
        var grandchild = new TestEntity();
        root.AddChild(child);
        child.AddChild(grandchild);
        var container = root.AddComponent(new ContainerComponent());

        container.Hide();

        Assert.False(root.GetActive());
        Assert.False(child.GetActive());
        Assert.False(grandchild.GetActive());

        container.Show();

        Assert.True(root.GetActive());
        Assert.True(child.GetActive());
        Assert.True(grandchild.GetActive());
    }
}
