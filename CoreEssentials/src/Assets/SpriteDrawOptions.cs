using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Assets;

/// <summary>
/// Parameter object for the optional draw settings of <see cref="Sprite.DrawFrame(SpriteBatch, Vector2, int, Color, SpriteDrawOptions)"/>.
/// </summary>
/// <param name="Rotation">The rotation angle of the sprite in radians.</param>
/// <param name="Scale">The scale to apply to the sprite. <c>null</c> means <see cref="Vector2.One"/>.</param>
/// <param name="Effects">Sprite effects like flipping horizontally or vertically.</param>
/// <param name="LayerDepth">The layer depth to draw the sprite at (0 to 1).</param>
public readonly record struct SpriteDrawOptions(
    float Rotation = 0f,
    Vector2? Scale = null,
    SpriteEffects Effects = SpriteEffects.None,
    float LayerDepth = 0f);
