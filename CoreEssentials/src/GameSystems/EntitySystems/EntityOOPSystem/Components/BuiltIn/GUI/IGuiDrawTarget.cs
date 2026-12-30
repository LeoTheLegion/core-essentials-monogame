using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// The minimal <see cref="SpriteBatch"/> surface GUI components draw through. Production
/// forwards each call to a real <see cref="SpriteBatch"/> (see
/// <c>EntitySystem</c>'s screen-space pass); tests supply a recording fake so draw
/// position, color, scale and opacity can be asserted without a graphics device.
/// </summary>
public interface IGuiDrawTarget
{
    /// <summary>Draws a filled rectangle in screen space.</summary>
    void DrawRectangle(Vector2 position, Vector2 size, Color color);

    /// <summary>Draws a texture stretched to fill the given rectangle, tinted.</summary>
    void DrawTexture(Texture2D texture, Vector2 position, Vector2 size, Color tint);

    /// <summary>
    /// Draws a sub-rectangle of <paramref name="texture"/> stretched to fill the given
    /// rectangle, tinted. Used by 9-slice panels to draw corners, edges and center
    /// independently so corner art is not distorted when the panel is resized.
    /// </summary>
    void DrawTextureRegion(Texture2D texture, Rectangle source, Vector2 position, Vector2 size, Color tint);

    /// <summary>Draws <paramref name="text"/> with <paramref name="font"/> at <paramref name="position"/>.</summary>
    void DrawString(SpriteFont font, string text, Vector2 position, Color color, float rotation, Vector2 origin, Vector2 scale);

    /// <summary>
    /// Draws <paramref name="text"/> with a FontStashSharp font at <paramref name="position"/>.
    /// <paramref name="drawScale"/> compensates the batch's UI transform (1/uiScale) so glyphs
    /// rasterized at window resolution are not scaled a second time.
    /// </summary>
    void DrawFontStashText(FontStashSharp.SpriteFontBase font, string text, Vector2 position, Color color, float rotation, float drawScale);
}
