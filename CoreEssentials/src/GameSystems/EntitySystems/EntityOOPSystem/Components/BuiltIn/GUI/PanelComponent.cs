using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CoreEssentials.Assets;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Renders a background rectangle (solid color and/or a stretched sprite) behind an
/// entity's child GUI components. The panel's bounds are the owning entity's
/// <see cref="Width"/>/<see cref="Height"/> — set them explicitly, or leave them at
/// zero and the panel draws nothing. Children are ordinary child entities; they draw
/// on top in the same screen-space pass (or world pass for world-space canvases).
/// </summary>
public class PanelComponent : EntityComponent, IDrawableComponent
{
    private Texture2D? _backgroundSprite;

    /// <summary>Gets or sets the width of the panel in pixels (unscaled).</summary>
    public float Width { get; set; }

    /// <summary>Gets or sets the height of the panel in pixels (unscaled).</summary>
    public float Height { get; set; }

    /// <summary>
    /// Gets or sets the solid background color. When null (the default) no solid
    /// background is drawn. Ignored while <see cref="BackgroundAsset"/> resolves to a
    /// texture (the sprite wins).
    /// </summary>
    public Color? BackgroundTint { get; set; }

    /// <summary>
    /// Gets or sets the sprite asset name drawn as the panel's background. When set
    /// and resolvable, it takes precedence over <see cref="BackgroundTint"/> and is
    /// tinted by <see cref="BackgroundColor"/>. With all <see cref="BorderLeft"/>,
    /// <see cref="BorderRight"/>, <see cref="BorderTop"/> and <see cref="BorderBottom"/>
    /// at zero the sprite is stretched to fill the panel; with any border set it is
    /// drawn 9-slice instead (corners fixed, edges and center stretched or tiled).
    /// </summary>
    public string BackgroundAsset { get; set; } = "";

    /// <summary>
    /// Gets or sets the width in texture pixels of the left border kept at its
    /// natural size when drawing 9-slice. Zero (the default) disables 9-slice.
    /// </summary>
    public float BorderLeft { get; set; }

    /// <summary>Gets or sets the width in texture pixels of the right border kept at its natural size when drawing 9-slice.</summary>
    public float BorderRight { get; set; }

    /// <summary>Gets or sets the height in texture pixels of the top border kept at its natural size when drawing 9-slice.</summary>
    public float BorderTop { get; set; }

    /// <summary>Gets or sets the height in texture pixels of the bottom border kept at its natural size when drawing 9-slice.</summary>
    public float BorderBottom { get; set; }

    /// <summary>
    /// Gets or sets whether the edges and center are tiled (repeated at natural size)
    /// instead of stretched when drawing 9-slice. Corners are always drawn once at
    /// natural size. Has no effect when all borders are zero.
    /// </summary>
    public bool TileEdges { get; set; }

    /// <summary>
    /// Gets or sets the tint applied to <see cref="BackgroundAsset"/> (default white).
    /// Only has an effect while a background sprite is assigned.
    /// </summary>
    public Color BackgroundColor { get; set; } = Color.White;

    /// <summary>Gets or sets whether the panel is drawn. Safe to set before or after attach.</summary>
    public bool Visible { get; set; } = true;

    /// <inheritdoc />
    public override void OnAttach()
    {
        base.OnAttach();

        if (!string.IsNullOrWhiteSpace(BackgroundAsset))
        {
            try
            {
                _backgroundSprite = ResolveBackgroundTexture(BackgroundAsset);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PanelComponent] Could not load background asset '{BackgroundAsset}': {ex.Message}");
                _backgroundSprite = null;
            }
        }
    }

    /// <inheritdoc />
    public override void OnDetach()
    {
        _backgroundSprite = null;
        base.OnDetach();
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch) => Draw(new SpriteBatchGuiDrawTarget(spriteBatch));

    /// <summary>
    /// Draws the panel background through <paramref name="target"/>. Visible to tests
    /// so background calls can be asserted without a graphics device.
    /// </summary>
    internal void Draw(IGuiDrawTarget target)
    {
        if (!Visible || Owner == null || Width <= 0 || Height <= 0)
            return;

        var position = Owner.Position;
        var size = new Vector2(Width, Height) * Owner.Scale;

        if (_backgroundSprite != null)
        {
            if (BorderLeft > 0 || BorderRight > 0 || BorderTop > 0 || BorderBottom > 0)
                DrawNineSlice(target, _backgroundSprite, position, size);
            else
                target.DrawTexture(_backgroundSprite, position, size, BackgroundColor);
        }
        else if (BackgroundTint.HasValue)
            target.DrawRectangle(position, size, BackgroundTint.Value);
    }

    private void DrawNineSlice(IGuiDrawTarget target, Texture2D texture, Vector2 position, Vector2 size)
    {
        var regions = ComputeNineSliceRegions(
            texture.Width, texture.Height,
            BorderLeft, BorderRight, BorderTop, BorderBottom,
            size.X, size.Y, TileEdges);

        foreach (var region in regions)
            target.DrawTextureRegion(texture, region.Source, position + region.Position, region.Size, BackgroundColor);
    }

    /// <summary>
    /// Computes the nine draw regions for a 9-slice panel: corners are drawn once at
    /// natural size, edges and center are stretched to fill the remaining space or,
    /// when <paramref name="tileEdges"/> is set, repeated at natural size (the last
    /// tile is clipped to the remaining space). Borders are clamped to half the
    /// texture size so opposite borders never overlap. Regions with a zero source
    /// or destination extent are omitted.
    /// </summary>
    internal static List<(Rectangle Source, Vector2 Position, Vector2 Size)> ComputeNineSliceRegions(
        int textureWidth, int textureHeight,
        float borderLeft, float borderRight, float borderTop, float borderBottom,
        float destWidth, float destHeight, bool tileEdges)
    {
        var left = Math.Clamp(borderLeft, 0f, Math.Min(textureWidth, destWidth) / 2f);
        var right = Math.Clamp(borderRight, 0f, Math.Min(textureWidth, destWidth) / 2f);
        var top = Math.Clamp(borderTop, 0f, Math.Min(textureHeight, destHeight) / 2f);
        var bottom = Math.Clamp(borderBottom, 0f, Math.Min(textureHeight, destHeight) / 2f);

        var regions = new List<(Rectangle, Vector2, Vector2)>();

        // Corners: fixed at natural size.
        AddRegion(regions, new Rectangle(0, 0, (int)left, (int)top), Vector2.Zero, new Vector2(left, top));
        AddRegion(regions, new Rectangle(textureWidth - (int)right, 0, (int)right, (int)top), new Vector2(destWidth - right, 0), new Vector2(right, top));
        AddRegion(regions, new Rectangle(0, textureHeight - (int)bottom, (int)left, (int)bottom), new Vector2(0, destHeight - bottom), new Vector2(left, bottom));
        AddRegion(regions, new Rectangle(textureWidth - (int)right, textureHeight - (int)bottom, (int)right, (int)bottom), new Vector2(destWidth - right, destHeight - bottom), new Vector2(right, bottom));

        // Edges and center: stretch, or tile at natural size.
        AddEdge(regions, new Rectangle((int)left, 0, textureWidth - (int)left - (int)right, (int)top),
            new Vector2(left, 0), new Vector2(destWidth - left - right, top), tileEdges);
        AddEdge(regions, new Rectangle((int)left, textureHeight - (int)bottom, textureWidth - (int)left - (int)right, (int)bottom),
            new Vector2(left, destHeight - bottom), new Vector2(destWidth - left - right, bottom), tileEdges);
        AddEdge(regions, new Rectangle(0, (int)top, (int)left, textureHeight - (int)top - (int)bottom),
            new Vector2(0, top), new Vector2(left, destHeight - top - bottom), tileEdges);
        AddEdge(regions, new Rectangle(textureWidth - (int)right, (int)top, (int)right, textureHeight - (int)top - (int)bottom),
            new Vector2(destWidth - right, top), new Vector2(right, destHeight - top - bottom), tileEdges);
        AddEdge(regions, new Rectangle((int)left, (int)top, textureWidth - (int)left - (int)right, textureHeight - (int)top - (int)bottom),
            new Vector2(left, top), new Vector2(destWidth - left - right, destHeight - top - bottom), tileEdges);

        return regions;
    }

    private static void AddRegion(List<(Rectangle Source, Vector2 Position, Vector2 Size)> regions,
        Rectangle source, Vector2 position, Vector2 size)
    {
        if (source.Width <= 0 || source.Height <= 0 || size.X <= 0 || size.Y <= 0)
            return;
        regions.Add((source, position, size));
    }

    private static void AddEdge(List<(Rectangle Source, Vector2 Position, Vector2 Size)> regions,
        Rectangle source, Vector2 position, Vector2 size, bool tile)
    {
        if (source.Width <= 0 || source.Height <= 0 || size.X <= 0 || size.Y <= 0)
            return;

        if (!tile)
        {
            regions.Add((source, position, size));
            return;
        }

        // Repeat at natural size; clip the final tile to the remaining space.
        var x = position.X;
        while (x < position.X + size.X)
        {
            var tileWidth = Math.Min(source.Width, position.X + size.X - x);
            var y = position.Y;
            while (y < position.Y + size.Y)
            {
                var tileHeight = Math.Min(source.Height, position.Y + size.Y - y);
                regions.Add((new Rectangle(source.X, source.Y, (int)tileWidth, (int)tileHeight),
                    new Vector2(x, y), new Vector2(tileWidth, tileHeight)));
                y += tileHeight;
            }
            x += tileWidth;
        }
    }

    /// <summary>
    /// Resolves a background sprite asset name to the texture drawn as the panel's
    /// background. Overridable for tests so no real content pipeline or graphics
    /// device is required.
    /// </summary>
    protected virtual Texture2D? ResolveBackgroundTexture(string assetName)
    {
        var sprite = AssetManager.LoadAsset<Sprite>(assetName);
        return sprite?.Texture?.Texture;
    }
}
