using System;
using Microsoft.Xna.Framework;

namespace CoreEssentials.Rendering;

/// <summary>Pure helper computing the centered destination rectangle for blitting a logical-size render target into a window.</summary>
public static class DisplayScaling
{
    /// <summary>
    /// Returns the largest rectangle of the logical aspect ratio that fits inside the window, centered
    /// (letterbox/pillarbox bars fill the remainder). Returns <see cref="Rectangle.Empty"/> for any zero or negative size.
    /// </summary>
    public static Rectangle GetDestinationRectangle(int logicalWidth, int logicalHeight, int windowWidth, int windowHeight, ScalingMode mode)
    {
        if (logicalWidth <= 0 || logicalHeight <= 0 || windowWidth <= 0 || windowHeight <= 0)
            return Rectangle.Empty;

        float scale = mode == ScalingMode.Integer ? IntegerScale(logicalWidth, logicalHeight, windowWidth, windowHeight) : FitScale(logicalWidth, logicalHeight, windowWidth, windowHeight);

        int width = Math.Max(1, (int)Math.Round(logicalWidth * scale));
        int height = Math.Max(1, (int)Math.Round(logicalHeight * scale));
        // Rounding can overshoot by one pixel on an exact fit; clamp to the window.
        width = Math.Min(width, windowWidth);
        height = Math.Min(height, windowHeight);

        return new Rectangle((windowWidth - width) / 2, (windowHeight - height) / 2, width, height);
    }

    /// <summary>
    /// Maps a window-pixel pointer position into logical coordinates using the same destination
    /// rectangle as <see cref="GetDestinationRectangle"/>. Returns false (and sets
    /// <paramref name="logicalPosition"/> to <see cref="Vector2.Zero"/>) when the point falls in a
    /// letterbox/pillarbox bar or any size is non-positive.
    /// </summary>
    public static bool TryWindowToLogical(Vector2 windowPosition, int logicalWidth, int logicalHeight, int windowWidth, int windowHeight, ScalingMode mode, out Vector2 logicalPosition)
    {
        var destination = GetDestinationRectangle(logicalWidth, logicalHeight, windowWidth, windowHeight, mode);
        if (destination.IsEmpty
            || windowPosition.X < destination.X || windowPosition.X >= destination.X + destination.Width
            || windowPosition.Y < destination.Y || windowPosition.Y >= destination.Y + destination.Height)
        {
            logicalPosition = Vector2.Zero;
            return false;
        }

        logicalPosition = new Vector2(
            (windowPosition.X - destination.X) * logicalWidth / destination.Width,
            (windowPosition.Y - destination.Y) * logicalHeight / destination.Height);
        return true;
    }

    /// <summary>
    /// Returns the SpriteBatch transform that maps logical GUI coordinates onto the window:
    /// scale by the destination rectangle's X ratio (same value for Y) and translate by its origin.
    /// Returns <see cref="Matrix.Identity"/> when any size is non-positive.
    /// </summary>
    public static Matrix GetUiTransform(int logicalWidth, int logicalHeight, int windowWidth, int windowHeight, ScalingMode mode)
    {
        var destination = GetDestinationRectangle(logicalWidth, logicalHeight, windowWidth, windowHeight, mode);
        if (destination.IsEmpty)
            return Matrix.Identity;

        float scale = destination.Width / (float)logicalWidth;
        return Matrix.CreateScale(scale) * Matrix.CreateTranslation(destination.X, destination.Y, 0);
    }

    private static float FitScale(int logicalWidth, int logicalHeight, int windowWidth, int windowHeight)
        => Math.Min(windowWidth / (float)logicalWidth, windowHeight / (float)logicalHeight);

    private static float IntegerScale(int logicalWidth, int logicalHeight, int windowWidth, int windowHeight)
    {
        int scale = Math.Min(windowWidth / logicalWidth, windowHeight / logicalHeight);
        return scale >= 1 ? scale : FitScale(logicalWidth, logicalHeight, windowWidth, windowHeight);
    }
}
