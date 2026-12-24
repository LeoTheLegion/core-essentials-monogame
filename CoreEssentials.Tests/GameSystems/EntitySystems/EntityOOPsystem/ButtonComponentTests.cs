using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem;

public class ButtonComponentTests
{
    private sealed class TestEntity : Entity
    {
        public override void Update(GameTime gameTime) { }
        public override void Render(SpriteBatch spriteBatch) { }
    }

    private sealed class RecordingButton : ButtonComponent
    {
        public FakeFont? Font;
        public Texture2D? BackgroundTexture;
        public string? LastFontAsset;
        public string? LastBackgroundAsset;

        protected override IGuiFont? ResolveFont(string assetName)
        {
            LastFontAsset = assetName;
            return Font ?? new FakeFont();
        }

        protected override Texture2D? ResolveBackgroundTexture(string assetName)
        {
            LastBackgroundAsset = assetName;
            return BackgroundTexture;
        }
    }

    // ===== Construction =====

    [Fact]
    public void Constructor_Default_HasSensibleDefaults()
    {
        var component = new ButtonComponent();

        Assert.Equal("", component.Text);
        Assert.Equal(Vector2.One, component.Scale);
        Assert.True(component.Visible);
        Assert.True(component.Enabled);
        Assert.Null(component.BackgroundTint);
        Assert.Equal("", component.BackgroundAsset);
        Assert.Equal(Color.White, component.BackgroundColor);
        Assert.Equal("Fonts/base", component.FontAsset);
        Assert.Equal(TextHorizontalAlignment.Center, component.TextHorizontalAlignment);
        Assert.Equal(TextVerticalAlignment.Center, component.TextVerticalAlignment);
        Assert.Equal(Color.White, component.TextColor);
        Assert.Equal(1.0f, component.Opacity);
        Assert.Equal(8f, component.PaddingX);
        Assert.Equal(4f, component.PaddingY);
        Assert.Equal(new Vector2(8, 4), component.Padding);
    }

    [Fact]
    public void Scale_Setter_ForwardsToOwner()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingButton { FontAsset = "Fonts/base" });

        component.Scale = new Vector2(2, 3);

        Assert.Equal(new Vector2(2, 3), entity.Scale);
        Assert.Equal(new Vector2(2, 3), component.Scale);
    }

    [Fact]
    public void Scale_Setter_Unattached_DoesNotThrow()
    {
        var component = new ButtonComponent();

        component.Scale = new Vector2(2, 3);

        Assert.Equal(Vector2.One, component.Scale);
    }

    [Fact]
    public void Draw_AppliesTextColorAndOpacity()
    {
        var entity = new TestEntity { Position = new Vector2(10, 20) };
        var font = new FakeFont();
        var component = entity.AddComponent(new RecordingButton
        {
            Font = font,
            FontAsset = "Fonts/base",
            TextColor = Color.Red,
            Opacity = 0.5f,
        });
        component.Text = "OK";

        component.Draw(new RecordingDrawTarget());

        Assert.Equal(Color.Red * 0.5f, Assert.Single(font.Draws).Color);
    }

    [Fact]
    public void PaddingXAndY_ChangeBackgroundSize()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingButton { FontAsset = "Fonts/base" });
        component.Text = "OK"; // measured (20, 20)

        component.PaddingX = 10f;
        component.PaddingY = 6f;

        Assert.Equal(new Vector2(40, 32), component.BackgroundSize);
    }

    [Fact]
    public void Padding_Vector_SyncsAxes()
    {
        var component = new ButtonComponent();

        component.Padding = new Vector2(12, 5);

        Assert.Equal(12f, component.PaddingX);
        Assert.Equal(5f, component.PaddingY);
        Assert.Equal(new Vector2(12, 5), component.Padding);
    }

    [Fact]
    public void WidthHeight_Explicit_OverridePlateSize()
    {
        var entity = new TestEntity { Scale = new Vector2(2, 1) };
        var component = entity.AddComponent(new RecordingButton { FontAsset = "Fonts/base" });
        component.Text = "OK";

        component.Width = 100f;
        component.Height = 50f;

        Assert.Equal(new Vector2(100, 50), component.BackgroundSize);
        Assert.Equal(200f, component.Width);
        Assert.Equal(50f, component.Height);
    }

    [Fact]
    public void WidthHeight_Zero_RestoresAutomaticSize()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingButton { FontAsset = "Fonts/base" });
        component.Text = "OK"; // auto plate (36, 28)

        component.Width = 100f;
        component.Height = 50f;
        component.Width = 0f;
        component.Height = 0f;

        Assert.Equal(new Vector2(36, 28), component.BackgroundSize);
    }

    [Fact]
    public void Constructor_WithText_SetsText()
    {
        var component = new ButtonComponent("OK");

        Assert.Equal("OK", component.Text);
    }

    // ===== Asset resolution =====

    [Fact]
    public void OnAttach_ResolvesFontAndBackgroundAssets()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingButton
        {
            FontAsset = "Fonts/base",
            BackgroundAsset = "Sprites/plate.xml",
        });

        Assert.Equal("Fonts/base", component.LastFontAsset);
        Assert.Equal("Sprites/plate.xml", component.LastBackgroundAsset);
    }

    [Fact]
    public void OnAttach_EmptyAssets_DoNotResolve()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingButton { FontAsset = "" });

        Assert.Null(component.LastFontAsset);
        Assert.Null(component.LastBackgroundAsset);
    }

    [Fact]
    public void OnAttach_DefaultFontAsset_ResolvesBaseFont()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingButton());

        Assert.Equal("Fonts/base", component.LastFontAsset);
    }

    // ===== Drawing =====

    [Fact]
    public void Draw_NoBackground_DrawsTextOnly()
    {
        var entity = new TestEntity { Position = new Vector2(10, 20) };
        var font = new FakeFont();
        var component = entity.AddComponent(new RecordingButton { Font = font, FontAsset = "Fonts/base" });
        component.Text = "OK";

        var target = new RecordingDrawTarget();
        component.Draw(target);

        Assert.Empty(target.Rectangles);
        Assert.Empty(target.Textures);
        var draw = Assert.Single(font.Draws);
        Assert.Equal("OK", draw.Text);
        // Centered by default in the (36, 28) plate: (10 + 8, 20 + 4).
        Assert.Equal(new Vector2(18, 24), draw.Position);
    }

    [Fact]
    public void Draw_TextLeftTop_KeepsTopLeftPosition()
    {
        var entity = new TestEntity { Position = new Vector2(10, 20) };
        var font = new FakeFont();
        var component = entity.AddComponent(new RecordingButton
        {
            Font = font,
            FontAsset = "Fonts/base",
            TextHorizontalAlignment = TextHorizontalAlignment.Left,
            TextVerticalAlignment = TextVerticalAlignment.Top,
        });
        component.Text = "OK";

        var target = new RecordingDrawTarget();
        component.Draw(target);

        Assert.Equal(new Vector2(10, 20), Assert.Single(font.Draws).Position);
    }

    [Fact]
    public void Draw_TextRightBottom_AlignsToPlateEdge()
    {
        var entity = new TestEntity { Position = new Vector2(10, 20) };
        var font = new FakeFont();
        var component = entity.AddComponent(new RecordingButton
        {
            Font = font,
            FontAsset = "Fonts/base",
            BackgroundTint = Color.Red,
            TextHorizontalAlignment = TextHorizontalAlignment.Right,
            TextVerticalAlignment = TextVerticalAlignment.Bottom,
        });
        component.Text = "OK"; // plate (36, 28), text (20, 20) -> offset (16, 8)

        var target = new RecordingDrawTarget();
        component.Draw(target);

        Assert.Equal(new Vector2(26, 28), Assert.Single(font.Draws).Position);
    }

    [Fact]
    public void Draw_TextCentered_WithBackgroundSprite()
    {
        var entity = new TestEntity { Position = new Vector2(10, 20) };
        var font = new FakeFont();
        var texture = (Texture2D)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
        var component = entity.AddComponent(new RecordingButton
        {
            Font = font,
            FontAsset = "Fonts/base",
            BackgroundAsset = "Sprites/plate.xml",
            BackgroundTexture = texture,
        });
        component.Text = "OK";

        var target = new RecordingDrawTarget();
        component.Draw(target);

        Assert.Equal(new Vector2(18, 24), Assert.Single(font.Draws).Position);
    }

    [Fact]
    public void Draw_BackgroundTint_DrawsRectangleBehindText()
    {
        var entity = new TestEntity { Position = new Vector2(10, 20) };
        var font = new FakeFont();
        var component = entity.AddComponent(new RecordingButton
        {
            Font = font,
            FontAsset = "Fonts/base",
            BackgroundTint = Color.Red,
        });
        component.Text = "OK"; // measured (20, 20)

        var target = new RecordingDrawTarget();
        component.Draw(target);

        var rect = Assert.Single(target.Rectangles);
        Assert.Equal(new Vector2(10, 20), rect.Position);
        // Plate = measured (20, 20) + padding (8, 4) per side, floored at (32, 20).
        Assert.Equal(new Vector2(36, 28), rect.Size);
        Assert.Equal(Color.Red, rect.Color);
        Assert.Single(font.Draws);
    }

    [Fact]
    public void Draw_BackgroundSprite_WinsOverTint()
    {
        var entity = new TestEntity { Position = new Vector2(10, 20) };
        var font = new FakeFont();
        // Uninitialized placeholder: recorded, never rendered in this test.
        var texture = (Texture2D)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
        var component = entity.AddComponent(new RecordingButton
        {
            Font = font,
            FontAsset = "Fonts/base",
            BackgroundAsset = "Sprites/plate.xml",
            BackgroundTexture = texture,
            BackgroundTint = Color.Red,
            BackgroundColor = Color.Blue,
        });
        component.Text = "OK";

        var target = new RecordingDrawTarget();
        component.Draw(target);

        Assert.Empty(target.Rectangles);
        var drawn = Assert.Single(target.Textures);
        Assert.Same(texture, drawn.Texture);
        Assert.Equal(Color.Blue, drawn.Tint);
        Assert.Equal(new Vector2(10, 20), drawn.Position);
        Assert.Equal(new Vector2(36, 28), drawn.Size);
    }

    [Fact]
    public void BackgroundSize_NoFont_FallsBackToMinimum()
    {
        var component = new ButtonComponent("OK");

        Assert.Equal(new Vector2(ButtonComponent.MinimumBackgroundWidth, ButtonComponent.MinimumBackgroundHeight),
            component.BackgroundSize);
    }

    [Fact]
    public void BackgroundSize_LargeText_ExceedsMinimum()
    {
        var entity = new TestEntity();
        var component = entity.AddComponent(new RecordingButton { FontAsset = "Fonts/base" });
        component.Text = "Long label"; // 10 chars -> measured (100, 20)

        Assert.Equal(new Vector2(116, 28), component.BackgroundSize);
    }

    [Fact]
    public void Draw_Invisible_DrawsNothing()
    {
        var entity = new TestEntity();
        var font = new FakeFont();
        var component = entity.AddComponent(new RecordingButton
        {
            Font = font,
            FontAsset = "Fonts/base",
            BackgroundTint = Color.Red,
            Visible = false,
        });
        component.Text = "OK";

        var target = new RecordingDrawTarget();
        component.Draw(target);

        Assert.Empty(target.Rectangles);
        Assert.Empty(font.Draws);
    }

    // ===== Hit-testing bounds =====

    [Fact]
    public void GetScreenBounds_MatchesDrawPositionAndMeasuredSize()
    {
        var entity = new TestEntity { Position = new Vector2(10, 20), Scale = new Vector2(2, 1) };
        var component = entity.AddComponent(new RecordingButton { FontAsset = "Fonts/base" });
        component.Text = "OK"; // plate (36, 28) -> rendered (72, 28)

        Assert.Equal(new Rectangle(10, 20, 72, 28), component.GetScreenBounds());
    }

    [Fact]
    public void GetScreenBounds_NoOwner_ReturnsEmpty()
    {
        var component = new ButtonComponent("OK");

        Assert.Equal(Rectangle.Empty, component.GetScreenBounds());
    }
}
