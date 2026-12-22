using System;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem;

public class StackComponentTests
{
    private sealed class TestEntity : Entity
    {
        public override void Update(GameTime gameTime) { }
        public override void Render(SpriteBatch spriteBatch) { }
    }

    private static TestEntity ChildWithPanel(TestEntity root, float width, float height)
    {
        var child = new TestEntity();
        child.AddComponent(new PanelComponent { Width = width, Height = height });
        root.AddChild(child);
        return child;
    }

    [Fact]
    public void Constructor_Defaults_AreVerticalPadding16Spacing12()
    {
        var component = new StackComponent();

        Assert.Equal(16f, component.Padding);
        Assert.Equal(12f, component.Spacing);
        Assert.False(component.Horizontal);
    }

    [Fact]
    public void Constructor_ViaReflection_UsesTrueParameterlessCtor()
    {
        var instance = Activator.CreateInstance(typeof(StackComponent));

        Assert.NotNull(instance);
        Assert.IsType<StackComponent>(instance);
    }

    [Fact]
    public void Update_Vertical_StacksWithPaddingAndSpacing()
    {
        var root = new TestEntity();
        var stack = root.AddComponent(new StackComponent { Padding = 10, Spacing = 5 });
        var first = ChildWithPanel(root, 100, 20);
        var second = ChildWithPanel(root, 100, 30);
        var third = ChildWithPanel(root, 100, 40);

        stack.Update(new GameTime());

        Assert.Equal(new Vector2(10, 10), first.LocalPosition);
        Assert.Equal(new Vector2(10, 35), second.LocalPosition);
        Assert.Equal(new Vector2(10, 70), third.LocalPosition);
    }

    [Fact]
    public void Update_Horizontal_StacksAlongX()
    {
        var root = new TestEntity();
        var stack = root.AddComponent(new StackComponent { Padding = 4, Spacing = 6, Horizontal = true });
        var first = ChildWithPanel(root, 20, 100);
        var second = ChildWithPanel(root, 30, 100);
        var third = ChildWithPanel(root, 40, 100);

        stack.Update(new GameTime());

        Assert.Equal(new Vector2(4, 4), first.LocalPosition);
        Assert.Equal(new Vector2(30, 4), second.LocalPosition);
        Assert.Equal(new Vector2(66, 4), third.LocalPosition);
    }

    [Fact]
    public void Update_InactiveChild_IsSkipped()
    {
        var root = new TestEntity();
        var stack = root.AddComponent(new StackComponent { Padding = 0, Spacing = 8 });
        var first = ChildWithPanel(root, 100, 20);
        var second = ChildWithPanel(root, 100, 30);
        var third = ChildWithPanel(root, 100, 40);
        second.SetActive(false);
        second.LocalPosition = new Vector2(-1, -1);

        stack.Update(new GameTime());

        Assert.Equal(new Vector2(0, 0), first.LocalPosition);
        Assert.Equal(new Vector2(-1, -1), second.LocalPosition);
        Assert.Equal(new Vector2(0, 28), third.LocalPosition);
    }

    [Fact]
    public void Update_InvisibleChild_IsSkipped()
    {
        var root = new TestEntity();
        var stack = root.AddComponent(new StackComponent { Padding = 0, Spacing = 8 });
        var first = ChildWithPanel(root, 100, 20);
        var second = ChildWithPanel(root, 100, 30);
        var third = ChildWithPanel(root, 100, 40);
        second.GetComponent<PanelComponent>()!.Visible = false;
        second.LocalPosition = new Vector2(-1, -1);

        stack.Update(new GameTime());

        Assert.Equal(new Vector2(0, 0), first.LocalPosition);
        Assert.Equal(new Vector2(-1, -1), second.LocalPosition);
        Assert.Equal(new Vector2(0, 28), third.LocalPosition);
    }

    [Fact]
    public void Update_ZeroChildren_DoesNothing()
    {
        var root = new TestEntity();
        var stack = root.AddComponent(new StackComponent { Padding = 10, Spacing = 5 });

        var ex = Record.Exception(() => stack.Update(new GameTime()));

        Assert.Null(ex);
        Assert.Empty(root.Children);
    }
}
