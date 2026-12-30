using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Production <see cref="IGuiDrawTarget"/>: forwards each call to a real
/// <see cref="SpriteBatch"/> opened by the screen-space GUI pass. Quad fills reuse a
/// lazily created 1x1 white texture, created once per <see cref="GraphicsDevice"/>.
/// </summary>
public sealed class SpriteBatchGuiDrawTarget : IGuiDrawTarget
{
    private readonly SpriteBatch _spriteBatch;
    private Texture2D? _whitePixel;
    private GraphicsDevice? _whitePixelDevice;

    /// <summary>Creates a draw target over <paramref name="spriteBatch"/>.</summary>
    public SpriteBatchGuiDrawTarget(SpriteBatch spriteBatch) => _spriteBatch = spriteBatch;

    /// <inheritdoc />
    public void DrawRectangle(Vector2 position, Vector2 size, Color color)
        => _spriteBatch.Draw(WhitePixel, position, null, color, 0f, Vector2.Zero, size, SpriteEffects.None, 0f);

    /// <inheritdoc />
    public void DrawTexture(Texture2D texture, Vector2 position, Vector2 size, Color tint)
        => _spriteBatch.Draw(texture,
            new Rectangle((int)position.X, (int)position.Y, (int)size.X, (int)size.Y),
            tint);

    /// <inheritdoc />
    public void DrawTextureRegion(Texture2D texture, Rectangle source, Vector2 position, Vector2 size, Color tint)
        => _spriteBatch.Draw(texture,
            new Rectangle((int)position.X, (int)position.Y, (int)size.X, (int)size.Y),
            source,
            tint);

    /// <inheritdoc />
    public void DrawString(SpriteFont font, string text, Vector2 position, Color color, float rotation, Vector2 origin, Vector2 scale)
        => _spriteBatch.DrawString(font, text, position, color, rotation, origin, scale, SpriteEffects.None, 0f);

    /// <inheritdoc />
    public void DrawFontStashText(FontStashSharp.SpriteFontBase font, string text, Vector2 position, Color color, float rotation, float drawScale)
        => font.DrawText(_spriteBatch, text, position, color, rotation, Vector2.Zero, new Vector2(drawScale), 0f, 0f, 0f,
            FontStashSharp.TextStyle.None, FontStashSharp.FontSystemEffect.None, 0);

    private Texture2D WhitePixel
    {
        get
        {
            if (_whitePixel == null || _whitePixelDevice != _spriteBatch.GraphicsDevice)
            {
                _whitePixelDevice = _spriteBatch.GraphicsDevice;
                _whitePixel = new Texture2D(_whitePixelDevice, 1, 1);
                _whitePixel.SetData(new[] { Color.White });
            }

            return _whitePixel;
        }
    }
}
