using System;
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
    /// Gets or sets the sprite asset name drawn as the panel's background, stretched
    /// to fill the panel. When set and resolvable, it takes precedence over
    /// <see cref="BackgroundTint"/> and is tinted by <see cref="BackgroundColor"/>.
    /// </summary>
    public string BackgroundAsset { get; set; } = "";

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
            target.DrawTexture(_backgroundSprite, position, size, BackgroundColor);
        else if (BackgroundTint.HasValue)
            target.DrawRectangle(position, size, BackgroundTint.Value);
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
