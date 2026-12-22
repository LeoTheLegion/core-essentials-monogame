using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Production <see cref="IGuiFont"/>: forwards measurement and drawing to a MonoGame
/// <see cref="SpriteFont"/> loaded via <see cref="CoreEssentials.Assets.FontAsset"/>.
/// </summary>
public sealed class SpriteFontGuiFont : IGuiFont
{
    private readonly SpriteFont _spriteFont;

    /// <summary>Creates a font adapter over <paramref name="spriteFont"/>.</summary>
    public SpriteFontGuiFont(SpriteFont spriteFont) => _spriteFont = spriteFont;

    /// <inheritdoc />
    public Vector2 MeasureString(string text) => _spriteFont.MeasureString(text);

    /// <inheritdoc />
    public void Draw(IGuiDrawTarget target, string text, Vector2 position, Color color, float rotation, Vector2 scale)
        => target.DrawString(_spriteFont, text, position, color, rotation, Vector2.Zero, scale);
}
