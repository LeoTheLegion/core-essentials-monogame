using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem;

public class LabelComponentTests
{
    private sealed class TestEntity : Entity
    {
        public override void Update(GameTime gameTime) { }
        public override void Render(Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch) { }
    }

    private sealed class RecordingLabel : LabelComponent
    {
        public FakeFont? Font;
        public string? LastAsset;

        protected override IGuiFont? ResolveFont(string assetName)
        {
            LastAsset = assetName;
            return Font ?? new FakeFont();
        }
    }

    // ===== Construction =====

    [Fact]
    public void Constructor_Default_HasSensibleDefaults()
    {
        var component = new LabelComponent();

        Assert.Equal("", component.Text);
        Assert.Equal(Color.White, component.TextColor);
        Assert.True(component.Visible);
        Assert.Equal(1.0f, component.Opacity);
        Assert.Equal("Fonts/base", component.FontAsset);
    }

    [Fact]
    public void Constructor_WithText_SetsText()
    {
        var component = new LabelComponent("Hello");

        Assert.Equal("Hello", component.Text);
    }

    [Fact]
    public void Scale_Setter_ForwardsToOwner()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingLabel { FontAsset = "Fonts/base" });

        component.Scale = new Vector2(2, 3);

        Assert.Equal(new Vector2(2, 3), entity.Scale);
        Assert.Equal(new Vector2(2, 3), component.Scale);
    }

    [Fact]
    public void Scale_Setter_Unattached_DoesNotThrow()
    {
        var component = new LabelComponent();

        component.Scale = new Vector2(2, 3);

        Assert.Equal(Vector2.One, component.Scale);
    }

    // ===== Font resolution =====

    [Fact]
    public void OnAttach_ResolvesFontAsset()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingLabel { FontAsset = "Fonts/base" });

        Assert.Equal("Fonts/base", component.LastAsset);
    }

    [Fact]
    public void OnAttach_DefaultFontAsset_ResolvesBaseFont()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingLabel());

        Assert.Equal("Fonts/base", component.LastAsset);
    }

    [Fact]
    public void OnAttach_EmptyFontAsset_DoesNotResolve()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingLabel { FontAsset = "" });

        Assert.Null(component.LastAsset);
        Assert.Equal(Vector2.Zero, component.MeasuredSize);
    }

    [Fact]
    public void MeasuredSize_UsesFontMeasurement()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingLabel { FontAsset = "Fonts/base" });
        component.Text = "Hello"; // 5 chars * 10px

        Assert.Equal(new Vector2(50, 20), component.MeasuredSize);
    }

    // ===== Drawing =====

    [Fact]
    public void Draw_NoCanvas_DrawsAtEntityPosition()
    {
        var entity = new TestEntity { Position = new Vector2(100, 50) };
        var font = new FakeFont();
        var component = entity.AddComponent(new RecordingLabel { Font = font, FontAsset = "Fonts/base" });
        component.Text = "Hi";

        component.Draw(new RecordingDrawTarget());

        var draw = Assert.Single(font.Draws);
        Assert.Equal("Hi", draw.Text);
        Assert.Equal(new Vector2(100, 50), draw.Position);
        Assert.Equal(Color.White, draw.Color);
    }

    [Fact]
    public void Draw_AppliesOpacityAndScaleAndRotation()
    {
        var entity = new TestEntity { Position = new Vector2(10, 10), Rotation = 0.5f, Scale = new Vector2(2, 3) };
        var font = new FakeFont();
        var component = entity.AddComponent(new RecordingLabel
        {
            Font = font,
            FontAsset = "Fonts/base",
            TextColor = Color.Red,
            Opacity = 0.5f,
        });
        component.Text = "Hi";

        component.Draw(new RecordingDrawTarget());

        var draw = Assert.Single(font.Draws);
        Assert.Equal(Color.Red * 0.5f, draw.Color);
        Assert.Equal(0.5f, draw.Rotation);
        Assert.Equal(new Vector2(2, 3), draw.Scale);
    }

    [Fact]
    public void Draw_Invisible_DrawsNothing()
    {
        var entity = new TestEntity();
        var font = new FakeFont();
        var component = entity.AddComponent(new RecordingLabel { Font = font, FontAsset = "Fonts/base", Visible = false });
        component.Text = "Hi";

        component.Draw(new RecordingDrawTarget());

        Assert.Empty(font.Draws);
    }

    [Fact]
    public void Draw_NoFont_DrawsNothing()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingLabel()); // no FontAsset
        component.Text = "Hi";

        // Must not throw; nothing is drawn (no font resolved).
        component.Draw(new RecordingDrawTarget());
    }

    [Fact]
    public void Draw_EmptyText_DrawsNothing()
    {
        var entity = new TestEntity();
        var font = new FakeFont();
        var component = entity.AddComponent(new RecordingLabel { Font = font, FontAsset = "Fonts/base" });

        component.Draw(new RecordingDrawTarget());

        Assert.Empty(font.Draws);
    }

    // ===== Alignment (canvas ancestor) =====

    [Fact]
    public void ResolveDrawPosition_DefaultAlignment_IsCanvasTopLeft()
    {
        var root = new TestEntity();
        root.AddComponent(new CanvasComponent());
        var component = root.AddComponent(new RecordingLabel { FontAsset = "Fonts/base" });
        component.Text = "Hi";

        // No explicit canvas size and no Game (no viewport fallback): rect is (0, 0).
        Assert.Equal(Vector2.Zero, component.ResolveDrawPosition(component.MeasuredSize));
    }

    [Fact]
    public void ResolveDrawPosition_Center_UsesCanvasSize()
    {
        var root = new TestEntity();
        var canvas = root.AddComponent(new CanvasComponent());
        canvas.Width = 800;
        canvas.Height = 600;
        var component = root.AddComponent(new RecordingLabel { FontAsset = "Fonts/base" });
        component.Text = "Hi"; // measured (20, 20)
        component.HorizontalAlignment = HorizontalAlignment.Center;
        component.VerticalAlignment = VerticalAlignment.Center;

        Assert.Equal(new Vector2(390, 290), component.ResolveDrawPosition(component.MeasuredSize));
    }

    [Fact]
    public void ResolveDrawPosition_Center_IsScaleAware()
    {
        var root = new TestEntity();
        var canvas = root.AddComponent(new CanvasComponent());
        canvas.Width = 800;
        canvas.Height = 600;
        root.Scale = new Vector2(2, 4);
        var component = root.AddComponent(new RecordingLabel { FontAsset = "Fonts/base" });
        component.Text = "Hi"; // measured (20, 20) -> rendered (40, 80)
        component.HorizontalAlignment = HorizontalAlignment.Center;
        component.VerticalAlignment = VerticalAlignment.Center;

        Assert.Equal(new Vector2(380, 260), component.ResolveDrawPosition(component.MeasuredSize));
    }

    [Fact]
    public void ResolveDrawPosition_RightBottom_EdgesOnCanvasEdges()
    {
        var root = new TestEntity();
        var canvas = root.AddComponent(new CanvasComponent());
        canvas.Width = 800;
        canvas.Height = 600;
        var component = root.AddComponent(new RecordingLabel { FontAsset = "Fonts/base" });
        component.Text = "Hi"; // measured (20, 20)
        component.HorizontalAlignment = HorizontalAlignment.Right;
        component.VerticalAlignment = VerticalAlignment.Bottom;

        Assert.Equal(new Vector2(780, 580), component.ResolveDrawPosition(component.MeasuredSize));
    }

    [Fact]
    public void ResolveDrawPosition_NoCanvas_ReturnsEntityPosition()
    {
        var entity = new TestEntity { Position = new Vector2(30, 40) };
        var component = entity.AddComponent(new RecordingLabel { FontAsset = "Fonts/base" });
        component.Text = "Hi";

        Assert.Equal(new Vector2(30, 40), component.ResolveDrawPosition(component.MeasuredSize));
    }

    [Fact]
    public void ResolveDrawPosition_WorldSpaceCanvas_ReBasesOnCanvasOwner()
    {
        var panel = new TestEntity { Position = new Vector2(600, 400) };
        var canvas = panel.AddComponent(new CanvasComponent(isScreenSpace: false));
        canvas.Width = 280;
        canvas.Height = 150;
        var child = new TestEntity();
        panel.AddChild(child);
        child.LocalPosition = new Vector2(0, 8);
        var component = child.AddComponent(new RecordingLabel { FontAsset = "Fonts/base" });
        component.Text = "Hi"; // measured (20, 20)
        component.HorizontalAlignment = HorizontalAlignment.Center;

        // Canvas-relative (130, 8) re-based on the panel's world position.
        Assert.Equal(new Vector2(730, 408), component.ResolveDrawPosition(component.MeasuredSize));
    }

    [Fact]
    public void ResolveDrawPosition_WithAnchorComponent_ReturnsEntityPositionAsIs()
    {
        var root = new TestEntity();
        root.AddComponent(new CanvasComponent { Width = 800, Height = 600 });
        var child = new TestEntity();
        root.AddChild(child);
        child.LocalPosition = new Vector2(390, 30); // anchor already placed the top-left
        child.AddComponent(new AnchorComponent());
        var component = child.AddComponent(new RecordingLabel { FontAsset = "Fonts/base" });
        component.Text = "Hi";

        // The anchor owns positioning; the draw must not re-apply the alignment offset.
        Assert.Equal(new Vector2(390, 30), component.ResolveDrawPosition(component.MeasuredSize));
    }
}
