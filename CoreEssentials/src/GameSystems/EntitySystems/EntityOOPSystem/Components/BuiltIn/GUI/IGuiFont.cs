using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// The minimal font surface GUI components need: measure text and draw it. Production
/// wraps a MonoGame <see cref="SpriteFont"/>; tests supply a fixed-size fake so draw
/// position and hit-test bounds can be asserted without a graphics device.
/// </summary>
public interface IGuiFont
{
    /// <summary>Measures <paramref name="text"/> in unscaled pixels.</summary>
    Vector2 MeasureString(string text);

    /// <summary>Draws <paramref name="text"/> through <paramref name="target"/>.</summary>
    void Draw(IGuiDrawTarget target, string text, Vector2 position, Color color, float rotation, Vector2 scale);

    /// <summary>
    /// Draws <paramref name="text"/> through <paramref name="target"/> at the given UI scale
    /// (window pixels per logical pixel). Default: ignores the UI scale and draws as usual.
    /// </summary>
    void Draw(IGuiDrawTarget target, string text, Vector2 position, Color color, float rotation, Vector2 scale, float uiScale)
        => Draw(target, text, position, color, rotation, scale);
}
