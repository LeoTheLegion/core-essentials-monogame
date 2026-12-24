using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CoreEssentials.Assets;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Renders a text label as part of an entity's own draw pass. The owning entity's
/// transform (position, scale, rotation) places the text; when the entity sits under
/// a <see cref="CanvasComponent"/>, <see cref="HorizontalAlignment"/> and
/// <see cref="VerticalAlignment"/> align the text within the canvas rect, with the
/// entity's position relative to the canvas entity acting as a margin offset.
/// </summary>
/// <remarks>
/// Text is drawn with a MonoGame <see cref="SpriteFont"/> resolved from the
/// <see cref="FontAsset"/> asset name (e.g. <c>Fonts/base</c>) through the
/// <see cref="AssetManager"/> on attach — the same pattern as
/// <see cref="SpriteComponent"/> — so a missing font logs and draws nothing.
/// Font size is baked into the <c>.spritefont</c> asset; there is no runtime size.
/// </remarks>
public class LabelComponent : EntityComponent, IDrawableComponent
{
    private IGuiFont? _font;

    /// <summary>
    /// Gets or sets the display text. Live pass-through: safe to set before or after attach.
    /// </summary>
    public string Text { get; set; } = "";

    /// <summary>
    /// Gets or sets the label's scale — the owning entity's scale. Scale lives on the entity's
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
    /// Gets the rendered width of the label in pixels: measured text size times the
    /// entity's X scale. Returns 0 when no font is loaded.
    /// </summary>
    public float Width => MeasuredSize.X * Scale.X;

    /// <summary>
    /// Gets the rendered height of the label in pixels: measured text size times the
    /// entity's Y scale. Returns 0 when no font is loaded.
    /// </summary>
    public float Height => MeasuredSize.Y * Scale.Y;

    /// <summary>
    /// Gets or sets the text color. Live pass-through: safe to set before or after attach.
    /// </summary>
    public Color TextColor { get; set; } = Color.White;

    /// <summary>
    /// Gets or sets whether the label is drawn. Safe to set before or after attach.
    /// </summary>
    public bool Visible { get; set; } = true;

    /// <summary>
    /// Gets or sets the opacity (0 = fully transparent, 1 = opaque). Safe to set before or after attach.
    /// </summary>
    public float Opacity { get; set; } = 1.0f;

    /// <summary>
    /// Gets or sets the <c>.spritefont</c> asset name used to render the text (e.g. <c>Fonts/base</c>).
    /// Resolved once on attach; when unloadable the label draws nothing. Defaults to
    /// <c>Fonts/base</c> so XML that omits the property still renders — set it to another asset
    /// (e.g. <c>Fonts/ComicMono</c>) for a themed look.
    /// </summary>
    public string FontAsset { get; set; } = "Fonts/base";

    /// <summary>
    /// Gets or sets how the label is positioned inside its canvas, horizontally.
    /// <see cref="HorizontalAlignment.Left"/> (default) puts the text's left edge on the canvas's
    /// left edge; <see cref="HorizontalAlignment.Center"/> centers it; <see cref="HorizontalAlignment.Right"/>
    /// puts its right edge on the canvas's right edge. The entity's position relative to the canvas
    /// entity offsets (margin) from that reference. No-op when there is no canvas ancestor.
    /// </summary>
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;

    /// <summary>
    /// Gets or sets how the label is positioned inside its canvas, vertically.
    /// <see cref="VerticalAlignment.Top"/> (default) puts the text's top edge on the canvas's top
    /// edge; <see cref="VerticalAlignment.Center"/> centers it; <see cref="VerticalAlignment.Bottom"/>
    /// puts its bottom edge on the canvas's bottom edge. No-op when there is no canvas ancestor.
    /// </summary>
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;

    /// <summary>Initializes a new instance of the <see cref="LabelComponent"/> class (template-friendly).</summary>
    public LabelComponent()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LabelComponent"/> class with initial text.</summary>
    /// <param name="text">The display text.</param>
    public LabelComponent(string text)
    {
        Text = text;
    }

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
                Console.WriteLine($"[LabelComponent] Could not load font asset '{FontAsset}': {ex.Message}");
                _font = null;
            }
        }
    }

    /// <inheritdoc />
    public override void OnDetach()
    {
        _font = null;
        base.OnDetach();
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch) => Draw(new SpriteBatchGuiDrawTarget(spriteBatch));

    /// <summary>
    /// Draws the label through <paramref name="target"/>. Visible to tests so draw position,
    /// color, scale and opacity can be asserted without a graphics device.
    /// </summary>
    internal void Draw(IGuiDrawTarget target)
    {
        if (!Visible || _font == null || Owner == null || string.IsNullOrEmpty(Text))
            return;

        var position = ResolveDrawPosition(_font.MeasureString(Text));
        var color = TextColor * Opacity;
        _font.Draw(target, Text, position, color, Owner.Rotation, Owner.Scale, UiScale);
    }

    /// <summary>Window pixels per logical pixel for the current UI transform; 1 when unknown (tests, world-space).</summary>
    internal float UiScale { get; set; } = 1f;

    /// <summary>
    /// Resolves the draw position. When the owner carries an <see cref="AnchorComponent"/>,
    /// the anchor has already placed the entity's top-left on the anchor point (accounting
    /// for this label's alignment), so the entity's position is used as-is. Otherwise, when
    /// a canvas ancestor exists, the alignment offset is applied on top of the entity's
    /// canvas-relative position (margin). The offset is computed in unscaled canvas pixels
    /// and the text is drawn scaled from the top-left origin, so scale-aware centering
    /// matches the rendered size.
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

        // Alignment shifts the text from that reference point within the canvas.
        var (canvasWidth, canvasHeight) = canvasComponent.GetCanvasSize();
        var renderedSize = new Vector2(measuredSize.X * Owner.Scale.X, measuredSize.Y * Owner.Scale.Y);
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
}
