using System;
using FontStashSharp;
using Microsoft.Xna.Framework;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// <see cref="IGuiFont"/> backed by FontStashSharp: glyphs are rasterized on demand at the
/// requested pixel size, so text stays crisp when the UI transform scales it to the window.
/// Measurement is at the logical font size; drawing folds the UI scale into the font size
/// (draw scale 1) instead of bitmap-scaling a pre-rasterized texture.
/// </summary>
public sealed class FontStashGuiFont : IGuiFont
{
    private readonly FontSystem _fontSystem;
    private readonly float _logicalFontSize;

    /// <summary>Creates a font adapter over a FontStashSharp <see cref="FontSystem"/> at the given logical size.</summary>
    public FontStashGuiFont(FontSystem fontSystem, float logicalFontSize)
    {
        _fontSystem = fontSystem ?? throw new ArgumentNullException(nameof(fontSystem));
        _logicalFontSize = logicalFontSize > 0f ? logicalFontSize : throw new ArgumentOutOfRangeException(nameof(logicalFontSize));
    }

    /// <summary>Creates a FontStashSharp system from TTF bytes and returns an adapter at the given logical size.</summary>
    public static FontStashGuiFont FromTtfBytes(byte[] ttfBytes, float logicalFontSize)
    {
        if (ttfBytes == null || ttfBytes.Length == 0)
            throw new ArgumentException("TTF bytes must be non-empty.", nameof(ttfBytes));

        var fontSystem = new FontSystem();
        fontSystem.AddFont(ttfBytes);
        return new FontStashGuiFont(fontSystem, logicalFontSize);
    }

    /// <summary>
    /// The whole-pixel size to rasterize at: logical size times the UI and entity scales,
    /// rounded to a whole pixel (minimum 1). Measurement stays at the logical size.
    /// </summary>
    public static float RasterizeSize(float logicalFontSize, float uiScale, float entityScale = 1f)
        => Math.Max(1f, (float)Math.Round(logicalFontSize * Math.Max(uiScale, 0f) * Math.Max(entityScale, 0f)));

    /// <summary>
    /// Snaps a window-space position to whole pixels so glyph stems don't straddle two pixels.
    /// Used by callers that draw outside the UI-transformed batch (e.g. world-space text).
    /// </summary>
    public static Vector2 SnapToWholePixels(Vector2 windowPosition)
        => new Vector2(
            (float)Math.Round(windowPosition.X, MidpointRounding.AwayFromZero),
            (float)Math.Round(windowPosition.Y, MidpointRounding.AwayFromZero));

    /// <inheritdoc />
    public Vector2 MeasureString(string text)
        => _fontSystem.GetFont(_logicalFontSize).MeasureString(text, null, 0f, 0f, FontSystemEffect.None, 0);

    /// <inheritdoc />
    public void Draw(IGuiDrawTarget target, string text, Vector2 position, Color color, float rotation, Vector2 scale)
        => Draw(target, text, position, color, rotation, scale, 1f);

    /// <summary>The draw scale that cancels the batch's UI transform: 1/uiScale (1 when uiScale is 0).</summary>
    public static float DrawScaleForUiScale(float uiScale)
        => uiScale > 0f ? 1f / uiScale : 1f;

    /// <inheritdoc />
    public void Draw(IGuiDrawTarget target, string text, Vector2 position, Color color, float rotation, Vector2 scale, float uiScale)
    {
        // Rasterize at window resolution (logical size × uiScale × entity scale), then draw
        // with scale 1/uiScale so the batch's UI transform restores the native size instead
        // of scaling the glyphs a second time. Position is in logical space; the batch
        // transform maps it to window space.
        var font = _fontSystem.GetFont(RasterizeSize(_logicalFontSize, uiScale, scale.X));
        target.DrawFontStashText(font, text, position, color, rotation, DrawScaleForUiScale(uiScale));
    }
}
