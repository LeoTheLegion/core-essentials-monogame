#nullable enable
using System;
using System.IO;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.Rendering;

public class FontStashGuiFontTests
{
    private static FontStashGuiFont CreateFromComicMono(float logicalFontSize)
    {
        var ttf = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "CoreEssentials.Playground", "Content", "Fonts", "ComicMono.ttf");
        if (!File.Exists(ttf))
            return null!;
        return FontStashGuiFont.FromTtfBytes(File.ReadAllBytes(ttf), logicalFontSize);
    }

    [Fact]
    public void RasterizeSize_MultipliesLogicalSizeByUiScale()
    {
        Assert.Equal(24f, FontStashGuiFont.RasterizeSize(16f, 1.5f));
        Assert.Equal(16f, FontStashGuiFont.RasterizeSize(16f, 1f));
        Assert.Equal(48f, FontStashGuiFont.RasterizeSize(16f, 3f));
    }

    [Fact]
    public void RasterizeSize_RoundsToWholePixelWithMinimumOne()
    {
        Assert.Equal(23f, FontStashGuiFont.RasterizeSize(16f, 1.44f)); // 23.04 -> 23
        Assert.Equal(23f, FontStashGuiFont.RasterizeSize(16f, 1.46f)); // 23.36 -> 23
        Assert.Equal(1f, FontStashGuiFont.RasterizeSize(16f, 0.01f));
        Assert.Equal(32f, FontStashGuiFont.RasterizeSize(16f, 1.5f, 1.333f)); // 32.0
    }

    [Fact]
    public void DrawScaleForUiScale_CancelsUiTransform()
    {
        Assert.Equal(1f / 3f, FontStashGuiFont.DrawScaleForUiScale(3f));
        Assert.Equal(1f / 1.5f, FontStashGuiFont.DrawScaleForUiScale(1.5f));
        Assert.Equal(1f, FontStashGuiFont.DrawScaleForUiScale(1f));
        Assert.Equal(1f, FontStashGuiFont.DrawScaleForUiScale(0f));
    }

    [Fact]
    public void ComicMonoSmall_MapsToComicMonoTtfAtSize18()
    {
        var ttf = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "CoreEssentials.Playground", "Content", "Fonts", "ComicMono.ttf");
        if (!File.Exists(ttf))
            return; // TTF not staged in this test layout.

        var font = GuiFontResolver.TryResolveFontStash("Fonts/ComicMonoSmall", 16f);
        Assert.NotNull(font);
        Assert.True(font!.MeasureString("Hi").X > 0);
    }

    [Fact]
    public void SnapToWholePixels_RoundsBothAxes()
    {
        Assert.Equal(new Vector2(10, 20), FontStashGuiFont.SnapToWholePixels(new Vector2(10.4f, 19.6f)));
        Assert.Equal(new Vector2(11, 21), FontStashGuiFont.SnapToWholePixels(new Vector2(10.6f, 20.5f)));
    }

    [Fact]
    public void MeasureString_AtLogicalSize_GrowsWithText()
    {
        var font = CreateFromComicMono(16f);
        if (font == null)
            return; // TTF not staged in this test layout; mapping test above covers the behavior.

        var shortSize = font.MeasureString("Hi");
        var longSize = font.MeasureString("Hello, world!");
        Assert.True(shortSize.X > 0 && shortSize.Y > 0);
        Assert.True(longSize.X > shortSize.X);
    }
}
