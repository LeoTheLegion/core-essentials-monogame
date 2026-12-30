using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem;

/// <summary>
/// Fixed-size font double: measures every string as (10 * length, 20) and records draws
/// so tests can assert position, color, rotation and scale without a graphics device.
/// </summary>
internal sealed class FakeFont : IGuiFont
{
    public readonly List<(string Text, Vector2 Position, Color Color, float Rotation, Vector2 Scale)> Draws = new();

    public Vector2 MeasureString(string text) => new(10f * (text?.Length ?? 0), 20f);

    public void Draw(IGuiDrawTarget target, string text, Vector2 position, Color color, float rotation, Vector2 scale)
        => Draws.Add((text, position, color, rotation, scale));
}

/// <summary>
/// Recording <see cref="IGuiDrawTarget"/>: captures rectangle and texture draws.
/// Text draws go through <see cref="IGuiFont.Draw"/> and are recorded by the font
/// double instead, so this target only sees background draws.
/// </summary>
internal sealed class RecordingDrawTarget : IGuiDrawTarget
{
    public readonly List<(Vector2 Position, Vector2 Size, Color Color)> Rectangles = new();
    public readonly List<(Texture2D Texture, Vector2 Position, Vector2 Size, Color Tint)> Textures = new();
    public readonly List<(Texture2D Texture, Rectangle Source, Vector2 Position, Vector2 Size, Color Tint)> TextureRegions = new();

    public void DrawRectangle(Vector2 position, Vector2 size, Color color) => Rectangles.Add((position, size, color));

    public void DrawTexture(Texture2D texture, Vector2 position, Vector2 size, Color tint) => Textures.Add((texture, position, size, tint));

    public void DrawTextureRegion(Texture2D texture, Rectangle source, Vector2 position, Vector2 size, Color tint)
        => TextureRegions.Add((texture, source, position, size, tint));

    public void DrawString(SpriteFont font, string text, Vector2 position, Color color, float rotation, Vector2 origin, Vector2 scale)
        => throw new System.NotSupportedException("Production SpriteFontGuiFont only; tests use FakeFont.");

    public void DrawFontStashText(FontStashSharp.SpriteFontBase font, string text, Vector2 position, Color color, float rotation, float drawScale)
        => throw new System.NotSupportedException("Production FontStashGuiFont only; tests use FakeFont.");
}
