using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CoreEssentials.Assets;
using CoreEssentials.Inputs;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Renders a clickable text button as part of an entity's own draw pass. The owning
/// entity's transform (position, scale, rotation) places the button; when the entity
/// sits under a <see cref="CanvasComponent"/>, <see cref="HorizontalAlignment"/> and
/// <see cref="VerticalAlignment"/> align it within the canvas rect, with the entity's
/// position relative to the canvas entity acting as a margin offset. Input is polled
/// each frame from <see cref="Input.Mouse"/>: a click fires when the button is released
/// inside its bounds after being pressed inside them.
/// </summary>
/// <remarks>
/// Text is drawn with a MonoGame <see cref="SpriteFont"/> resolved from the
/// <see cref="FontAsset"/> asset name (e.g. <c>Fonts/base</c>) through the
/// <see cref="AssetManager"/> on attach — the same pattern as
/// <see cref="SpriteComponent"/>. Font size is baked into the <c>.spritefont</c> asset.
/// </remarks>
public class ButtonComponent : EntityComponent, IDrawableComponent
{
    private IGuiFont? _font;
    private Texture2D? _backgroundSprite;
    private bool _pressedInside;
    private float? _explicitWidth;
    private float? _explicitHeight;

    /// <summary>Occurs when the button is clicked by the user.</summary>
    public event Action? Clicked;

    /// <summary>Gets or sets the display text. Live pass-through; safe to set before or after attach.</summary>
    public string Text { get; set; } = "";

    /// <summary>
    /// Gets or sets the button's scale — the owning entity's scale. Scale lives on the entity's
    /// transform; setting this forwards to <see cref="Entity.Scale"/> when attached (no-op
    /// when unattached), so XML <c>Scale</c> properties apply instead of being dropped.
    /// </summary>
    public Vector2 Scale
    {
        get => Owner?.Scale ?? Vector2.One;
        set
        {
            if (Owner != null)
                Owner.Scale = value;
        }
    }

    /// <summary>
    /// Gets or sets the rendered width of the button in pixels. When set to a positive
    /// value, the background plate uses that unscaled width instead of the measured text
    /// size plus padding. Setting it to 0 or less restores the automatic text-plus-padding
    /// size. The getter returns the plate width times the entity's X scale.
    /// </summary>
    public float Width
    {
        get => BackgroundSize.X * Scale.X;
        set => _explicitWidth = value > 0f ? value : null;
    }

    /// <summary>
    /// Gets or sets the rendered height of the button in pixels. When set to a positive
    /// value, the background plate uses that unscaled height instead of the measured text
    /// size plus padding. Setting it to 0 or less restores the automatic text-plus-padding
    /// size. The getter returns the plate height times the entity's Y scale.
    /// </summary>
    public float Height
    {
        get => BackgroundSize.Y * Scale.Y;
        set => _explicitHeight = value > 0f ? value : null;
    }

    /// <summary>Gets or sets the horizontal padding added around the text in the background plate (unscaled pixels). Defaults to 8.</summary>
    public float PaddingX { get; set; } = BackgroundPaddingX;

    /// <summary>Gets or sets the vertical padding added around the text in the background plate (unscaled pixels). Defaults to 4.</summary>
    public float PaddingY { get; set; } = BackgroundPaddingY;

    /// <summary>Gets or sets the background-plate padding as a vector: X is <see cref="PaddingX"/>, Y is <see cref="PaddingY"/>.</summary>
    public Vector2 Padding
    {
        get => new Vector2(PaddingX, PaddingY);
        set
        {
            PaddingX = value.X;
            PaddingY = value.Y;
        }
    }

    /// <summary>Gets or sets the text color. Live pass-through: safe to set before or after attach. Defaults to white.</summary>
    public Color TextColor { get; set; } = Color.White;

    /// <summary>Gets or sets the text opacity (0 = fully transparent, 1 = opaque). Safe to set before or after attach. Defaults to 1.</summary>
    public float Opacity { get; set; } = 1.0f;

    /// <summary>Gets or sets whether the button is drawn. Safe to set before or after attach.</summary>
    public bool Visible { get; set; } = true;

    /// <summary>Gets or sets whether the button receives input. Safe to set before or after attach.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Gets or sets how the button is positioned inside its canvas, horizontally.
    /// <see cref="HorizontalAlignment.Left"/> (default) puts the button's left edge on the canvas's
    /// left edge; <see cref="HorizontalAlignment.Center"/> centers it; <see cref="HorizontalAlignment.Right"/>
    /// puts its right edge on the canvas's right edge. No-op when there is no canvas ancestor.
    /// </summary>
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;

    /// <summary>
    /// Gets or sets how the button is positioned inside its canvas, vertically.
    /// <see cref="VerticalAlignment.Top"/> (default) puts the button's top edge on the canvas's top
    /// edge; <see cref="VerticalAlignment.Center"/> centers it; <see cref="VerticalAlignment.Bottom"/>
    /// puts its bottom edge on the canvas's bottom edge. No-op when there is no canvas ancestor.
    /// </summary>
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;

    /// <summary>Gets or sets how the text is aligned inside the button's box, horizontally. Centered by default.</summary>
    public TextHorizontalAlignment TextHorizontalAlignment { get; set; } = TextHorizontalAlignment.Center;

    /// <summary>Gets or sets how the text is aligned inside the button's box, vertically. Centered by default.</summary>
    public TextVerticalAlignment TextVerticalAlignment { get; set; } = TextVerticalAlignment.Center;

    /// <summary>
    /// Gets or sets an optional background tint. When null (the default), the button renders
    /// no opaque background box. When set, a solid background of that color is drawn behind the
    /// text. Ignored while <see cref="BackgroundAsset"/> is set (the sprite wins).
    /// </summary>
    public Color? BackgroundTint { get; set; }

    /// <summary>
    /// Gets or sets the sprite asset name drawn as the button's background, stretched to fill
    /// the button's background area. When set, it takes precedence over <see cref="BackgroundTint"/>
    /// and is tinted by <see cref="BackgroundColor"/>.
    /// </summary>
    public string BackgroundAsset { get; set; } = "";

    /// <summary>
    /// Gets or sets the tint applied to <see cref="BackgroundAsset"/> (default white). Only has an
    /// effect while a background sprite is assigned.
    /// </summary>
    public Color BackgroundColor { get; set; } = Color.White;

    /// <summary>
    /// Gets or sets the <c>.spritefont</c> asset name used to render the text (e.g. <c>Fonts/base</c>).
    /// Resolved once on attach; when unloadable the text draws nothing. Defaults to
    /// <c>Fonts/base</c> so XML that omits the property still renders — set it to another asset
    /// (e.g. <c>Fonts/ComicMonoSmall</c>) for a themed look.
    /// </summary>
    public string FontAsset { get; set; } = "Fonts/base";

    /// <summary>
    /// Gets the measured size of the current text in pixels (unscaled), or
    /// <see cref="Vector2.Zero"/> when no font is loaded. Returns 0 when not attached.
    /// Never throws: a font that cannot measure (unloaded, missing glyphs, or a
    /// stub in tests) reports zero so layout and draw code degrade gracefully.
    /// </summary>
    public Vector2 MeasuredSize
    {
        get
        {
            if (_font == null)
                return Vector2.Zero;

            try
            {
                return _font.MeasureString(Text);
            }
            catch (Exception)
            {
                return Vector2.Zero;
            }
        }
    }

    /// <summary>Initializes a new instance of the <see cref="ButtonComponent"/> class (template-friendly).</summary>
    public ButtonComponent()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ButtonComponent"/> class with initial text.</summary>
    /// <param name="text">The display text on the button.</param>
    public ButtonComponent(string text)
    {
        Text = text;
    }

    /// <inheritdoc />
    public override void OnAttach()
    {
        base.OnAttach();

        if (!string.IsNullOrWhiteSpace(FontAsset))
        {
            try
            {
                _font = ResolveFont(FontAsset);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ButtonComponent] Could not load font asset '{FontAsset}': {ex.Message}");
                _font = null;
            }
        }

        if (!string.IsNullOrWhiteSpace(BackgroundAsset))
        {
            try
            {
                _backgroundSprite = ResolveBackgroundTexture(BackgroundAsset);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ButtonComponent] Could not load background asset '{BackgroundAsset}': {ex.Message}");
                _backgroundSprite = null;
            }
        }
    }

    /// <inheritdoc />
    public override void OnDetach()
    {
        _font = null;
        _backgroundSprite = null;
        _pressedInside = false;
        base.OnDetach();
    }

    /// <inheritdoc />
    public override void Update(GameTime gameTime)
    {
        if (!Visible || !Enabled || Owner == null)
            return;

        var bounds = GetScreenBounds();
        // Hit-test in logical space: map the window-pixel pointer through the scaling destination.
        var inside = Game != null
            && Input.TryWindowToLogical(Input.Mouse.Position, Game, out var logicalPosition)
            && bounds.Contains(logicalPosition);

        if (Input.Mouse.IsButtonPressedOnce(MouseButton.Left) && inside)
            _pressedInside = true;

        if (Input.Mouse.IsButtonReleasedOnce(MouseButton.Left))
        {
            if (_pressedInside && inside)
                RaiseClicked();

            _pressedInside = false;
        }
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch) => Draw(new SpriteBatchGuiDrawTarget(spriteBatch));

    /// <summary>
    /// Draws the button through <paramref name="target"/>. Visible to tests so draw calls
    /// and hit-test bounds can be asserted without a graphics device.
    /// </summary>
    internal void Draw(IGuiDrawTarget target)
    {
        if (!Visible || Owner == null)
            return;

        var position = ResolveDrawPosition(MeasuredSize);
        var size = BackgroundSize * Owner.Scale;

        if (_backgroundSprite != null)
            target.DrawTexture(_backgroundSprite, position, size, BackgroundColor);
        else if (BackgroundTint.HasValue)
            target.DrawRectangle(position, size, BackgroundTint.Value);

        if (_font != null && !string.IsNullOrEmpty(Text))
            _font.Draw(target, Text, ResolveTextPosition(position, size), TextColor * Opacity, Owner.Rotation, Owner.Scale, UiScale);
    }

    // Offsets text within the (scaled) background box; unchanged when the box is not larger than the text.
    internal Vector2 ResolveTextPosition(Vector2 boxPosition, Vector2 boxSize)
    {
        var textSize = MeasuredSize * Owner!.Scale;
        float fx = boxSize.X > textSize.X
            ? TextHorizontalAlignment switch { TextHorizontalAlignment.Left => 0f, TextHorizontalAlignment.Right => 1f, _ => 0.5f }
            : 0f;
        float fy = boxSize.Y > textSize.Y
            ? TextVerticalAlignment switch { TextVerticalAlignment.Top => 0f, TextVerticalAlignment.Bottom => 1f, _ => 0.5f }
            : 0f;
        return boxPosition + new Vector2((boxSize.X - textSize.X) * fx, (boxSize.Y - textSize.Y) * fy);
    }

    /// <summary>Window pixels per logical pixel for the current UI transform; 1 when unknown (tests, world-space).</summary>
    internal float UiScale { get; set; } = 1f;

    /// <summary>
    /// Size (unscaled) of the button's background plate: an explicit <see cref="Width"/> /
    /// <see cref="Height"/> when set, otherwise the measured text size plus
    /// <see cref="PaddingX"/> / <see cref="PaddingY"/>, floored at a minimum so an unloaded
    /// font (or a short label) still yields a visible, clickable background. The text itself
    /// draws at the unpadded position, so the plate reads as padding around the text.
    /// </summary>
    public Vector2 BackgroundSize
    {
        get
        {
            var text = MeasuredSize;
            return new Vector2(
                _explicitWidth ?? Math.Max(text.X + 2 * PaddingX, MinimumBackgroundWidth),
                _explicitHeight ?? Math.Max(text.Y + 2 * PaddingY, MinimumBackgroundHeight));
        }
    }

    /// <summary>Gets the minimum background width (unscaled pixels) when the measured text is smaller.</summary>
    public const float MinimumBackgroundWidth = 32f;

    /// <summary>Gets the minimum background height (unscaled pixels) when the measured text is smaller.</summary>
    public const float MinimumBackgroundHeight = 20f;

    /// <summary>Gets the horizontal padding added around the text in the background plate (unscaled pixels).</summary>
    public const float BackgroundPaddingX = 8f;

    /// <summary>Gets the vertical padding added around the text in the background plate (unscaled pixels).</summary>
    public const float BackgroundPaddingY = 4f;

    /// <summary>
    /// Resolves the draw position. When the owner carries an <see cref="AnchorComponent"/>,
    /// the anchor has already placed the entity's top-left on the anchor point (accounting
    /// for this button's alignment), so the entity's position is used as-is. Otherwise, when
    /// a canvas ancestor exists, the alignment offset is applied on top of the entity's
    /// canvas-relative position (margin). Mirrors <see cref="LabelComponent"/>.
    /// </summary>
    internal Vector2 ResolveDrawPosition(Vector2 measuredSize)
    {
        if (Owner == null)
            return Vector2.Zero;

        if (Owner.Components.Any(c => c is AnchorComponent))
            return Owner.Position;

        var canvasComponent = CanvasComponent.FindCanvas(Owner);
        if (canvasComponent == null || canvasComponent.Owner == null)
            return Owner.Position;

        // When the entity owns its own canvas (e.g. a prefab button instance with a
        // CanvasComponent on the same entity), its Position is already the canvas-relative
        // margin — subtracting the canvas owner's position would collapse it to zero.
        var margin = ReferenceEquals(canvasComponent.Owner, Owner)
            ? Owner.Position
            : Owner.Position - canvasComponent.Owner.Position;

        // Alignment shifts the button from that reference point within the canvas.
        // Use the plate size (explicit Width/Height or text + padding), not the raw
        // measured text size, so fixed-size buttons align by their visible bounds.
        var (canvasWidth, canvasHeight) = canvasComponent.GetCanvasSize();
        var renderedSize = BackgroundSize * Owner.Scale;
        float x = HorizontalAlignment switch
        {
            HorizontalAlignment.Left => 0f,
            HorizontalAlignment.Center => canvasWidth * 0.5f - renderedSize.X * 0.5f,
            HorizontalAlignment.Right => canvasWidth - renderedSize.X,
            _ => 0f
        };
        float y = VerticalAlignment switch
        {
            VerticalAlignment.Top => 0f,
            VerticalAlignment.Center => canvasHeight * 0.5f - renderedSize.Y * 0.5f,
            VerticalAlignment.Bottom => canvasHeight - renderedSize.Y,
            _ => 0f
        };

        var canvasRelative = margin + new Vector2(x, y);

        // Screen-space canvases draw through the identity batch, where canvas-relative
        // coordinates ARE screen coordinates. World-space canvases draw through the
        // camera-transformed batch, so re-base on the canvas owner's world position.
        return canvasComponent.IsScreenSpace
            ? canvasRelative
            : canvasComponent.Owner.Position + canvasRelative;
    }

    /// <summary>
    /// Gets the axis-aligned screen-space bounds of the button, used for hit-testing.
    /// Mirrors the position/size computed by the <c>Draw</c> methods.
    /// </summary>
    internal Rectangle GetScreenBounds()
    {
        if (Owner == null)
            return Rectangle.Empty;

        var position = ResolveDrawPosition(MeasuredSize);
        var size = BackgroundSize * Owner.Scale;
        return new Rectangle(
            (int)Math.Round(position.X),
            (int)Math.Round(position.Y),
            (int)Math.Round(size.X),
            (int)Math.Round(size.Y));
    }

    /// <summary>
    /// Raises the <see cref="Clicked"/> event. Use for programmatic clicks (and
    /// tests); normal input fires it from <see cref="Update"/> on mouse release.
    /// </summary>
    public virtual void RaiseClicked() => Clicked?.Invoke();

    /// <summary>
    /// Resolves the configured font asset to a drawable font. Overridable for tests
    /// so no real content pipeline or graphics device is required.
    /// </summary>
    protected virtual IGuiFont? ResolveFont(string assetName)
    {
        var fontStash = GuiFontResolver.TryResolveFontStash(assetName, LogicalFontSize);
        if (fontStash != null)
            return fontStash;

        var spriteFont = GuiFontResolver.ResolveSpriteFont(assetName);
        return spriteFont == null ? null : new SpriteFontGuiFont(spriteFont);
    }

    /// <summary>Logical font size (pixels) used when rendering from a TTF via FontStashSharp.</summary>
    public float LogicalFontSize { get; set; } = 16f;

    /// <summary>
    /// Resolves a background sprite asset name to the texture drawn as the button's background.
    /// Loads the <see cref="Sprite"/> through the <see cref="AssetManager"/> and returns its
    /// underlying texture (null when the asset has none). Overridable for tests so no real
    /// content pipeline or graphics device is required.
    /// </summary>
    protected virtual Texture2D? ResolveBackgroundTexture(string assetName)
    {
        var sprite = AssetManager.LoadAsset<Sprite>(assetName);
        return sprite?.Texture?.Texture;
    }
}
