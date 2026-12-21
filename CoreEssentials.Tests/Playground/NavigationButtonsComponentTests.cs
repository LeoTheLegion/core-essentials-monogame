using System.Linq;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using CoreEssentials.Playground.Components;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.Playground;

public class NavigationButtonsComponentTests
{
    private sealed class TestEntity : Entity
    {
        public override void Update(GameTime gameTime) { }
        public override void Render(Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch) { }
    }

    private sealed class RecordingNavButtons : NavigationButtonsComponent
    {
        public int PreviousCalls;
        public int NextCalls;
        protected override void PreviousScene() => PreviousCalls++;
        protected override void NextScene() => NextCalls++;
    }

    private static ButtonComponent[] GetButtons(Entity host)
        => host.Children.SelectMany(c => c.Children)
            .Select(c => c.GetComponent<ButtonComponent>())
            .OfType<ButtonComponent>()
            .ToArray();

    [Fact]
    public void OnAttach_CreatesTwoAnchoredButtonsUnderACanvas()
    {
        var host = new TestEntity();
        host.AddComponent(new NavigationButtonsComponent());

        Assert.Single(host.Children);
        var navRoot = host.Children[0];
        Assert.NotNull(navRoot.GetComponent<CanvasComponent>());
        Assert.True(navRoot.GetComponent<CanvasComponent>()!.IsScreenSpace);

        var buttons = GetButtons(host);
        Assert.Equal(2, buttons.Length);
        Assert.Contains(buttons, b => b.Text == "< Previous");
        Assert.Contains(buttons, b => b.Text == "Next >");
    }

    [Fact]
    public void OnAttach_PreviousButton_AnchoredBottomLeft_NextAnchoredBottomRight()
    {
        var host = new TestEntity();
        host.AddComponent(new NavigationButtonsComponent());

        var navRoot = host.Children[0];
        var previousHost = navRoot.Children.Single(c => c.GetComponent<ButtonComponent>()!.Text == "< Previous");
        var nextHost = navRoot.Children.Single(c => c.GetComponent<ButtonComponent>()!.Text == "Next >");

        Assert.Equal(AnchorPreset.BottomLeft, previousHost.GetComponent<AnchorComponent>()!.Preset);
        Assert.Equal(AnchorPreset.BottomRight, nextHost.GetComponent<AnchorComponent>()!.Preset);
    }

    [Fact]
    public void OnAttach_CustomTextsAndFont_AreApplied()
    {
        var host = new TestEntity();
        host.AddComponent(new NavigationButtonsComponent
        {
            PreviousText = "Back",
            NextText = "Forward",
            FontAsset = "Fonts/ComicMono",
        });

        var buttons = GetButtons(host);
        Assert.Contains(buttons, b => b.Text == "Back" && b.FontAsset == "Fonts/ComicMono");
        Assert.Contains(buttons, b => b.Text == "Forward" && b.FontAsset == "Fonts/ComicMono");
    }

    [Fact]
    public void PreviousButtonClick_NavigatesPrevious()
    {
        var host = new TestEntity();
        var comp = host.AddComponent(new RecordingNavButtons());

        var previous = GetButtons(host).Single(b => b.Text == "< Previous");
        previous.RaiseClicked();

        Assert.Equal(1, comp.PreviousCalls);
        Assert.Equal(0, comp.NextCalls);
    }

    [Fact]
    public void NextButtonClick_NavigatesNext()
    {
        var host = new TestEntity();
        var comp = host.AddComponent(new RecordingNavButtons());

        var next = GetButtons(host).Single(b => b.Text == "Next >");
        next.RaiseClicked();

        Assert.Equal(0, comp.PreviousCalls);
        Assert.Equal(1, comp.NextCalls);
    }

    [Fact]
    public void OnAttach_AdoptsNavRootIntoEntitySystem()
    {
        var system = new EntitySystem();
        var host = system.CreateEntity<TestEntity>();
        host.AddComponent(new NavigationButtonsComponent());

        // Runtime-created children must be registered, or Update/Render never reach them.
        Assert.Contains(host.Children[0], system.GetEntities());
        Assert.True(system.GetEntities().Any(e => e.GetComponent<AnchorComponent>() != null));
        Assert.True(system.GetEntities().Any(e => e.GetComponent<ButtonComponent>() != null));
    }

    [Fact]
    public void OnDetach_RemovesNavRootAndUnsubscribes()
    {
        var host = new TestEntity();
        var comp = host.AddComponent(new RecordingNavButtons());
        var next = GetButtons(host).Single(b => b.Text == "Next >");

        // Components register under their runtime type, so detach by that type.
        host.RemoveComponent<RecordingNavButtons>();

        Assert.Empty(host.Children);
        // Unsubscribed: a stale raise must not navigate.
        next.RaiseClicked();
        Assert.Equal(0, comp.NextCalls);
    }
}
