#nullable enable
using CoreEssentials.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.Rendering;

public class DisplayScalingTests
{
    [Fact]
    public void Fit_1280x720_Into_3840x2160_FillsExactly()
        => Assert.Equal(new Rectangle(0, 0, 3840, 2160),
            DisplayScaling.GetDestinationRectangle(1280, 720, 3840, 2160, ScalingMode.Fit));

    [Fact]
    public void Fit_1280x720_Into_1920x1080_FillsExactly()
        => Assert.Equal(new Rectangle(0, 0, 1920, 1080),
            DisplayScaling.GetDestinationRectangle(1280, 720, 1920, 1080, ScalingMode.Fit));

    [Fact]
    public void Fit_1280x720_Into_4x3_Window_LetterboxesTopAndBottom()
    {
        // 1600x1200 is 4:3; 16:9 content fits width, centered vertically.
        var rect = DisplayScaling.GetDestinationRectangle(1280, 720, 1600, 1200, ScalingMode.Fit);
        Assert.Equal(new Rectangle(0, 150, 1600, 900), rect);
        Assert.Equal(rect.Y, 1200 - rect.Y - rect.Height);
    }

    [Fact]
    public void Integer_1280x720_Into_3840x2160_Gives3x()
        => Assert.Equal(new Rectangle(0, 0, 3840, 2160),
            DisplayScaling.GetDestinationRectangle(1280, 720, 3840, 2160, ScalingMode.Integer));

    [Fact]
    public void Integer_1280x720_Into_2000x1200_Gives1xCentered()
        => Assert.Equal(new Rectangle(360, 240, 1280, 720),
            DisplayScaling.GetDestinationRectangle(1280, 720, 2000, 1200, ScalingMode.Integer));

    [Fact]
    public void WindowToLogical_Fit_ExactFit_MapsWindowCenterToLogicalCenter()
    {
        Assert.True(DisplayScaling.TryWindowToLogical(new Vector2(960, 540), 1280, 720, 1920, 1080, ScalingMode.Fit, out var logical));
        Assert.Equal(new Vector2(640, 360), logical);
    }

    [Fact]
    public void WindowToLogical_Fit_Letterbox_RejectsBarAndMapsInside()
    {
        // 1600x1200 window: destination is (0, 150, 1600, 900).
        Assert.False(DisplayScaling.TryWindowToLogical(new Vector2(800, 100), 1280, 720, 1600, 1200, ScalingMode.Fit, out _));
        Assert.True(DisplayScaling.TryWindowToLogical(new Vector2(800, 600), 1280, 720, 1600, 1200, ScalingMode.Fit, out var logical));
        Assert.Equal(new Vector2(640, 360), logical);
    }

    [Fact]
    public void WindowToLogical_Integer_1xCentered_MapsAndRejectsOutside()
    {
        // 2000x1200 window: destination is (360, 240, 1280, 720).
        Assert.False(DisplayScaling.TryWindowToLogical(new Vector2(359, 600), 1280, 720, 2000, 1200, ScalingMode.Integer, out _));
        Assert.True(DisplayScaling.TryWindowToLogical(new Vector2(360, 240), 1280, 720, 2000, 1200, ScalingMode.Integer, out var origin));
        Assert.Equal(Vector2.Zero, origin);
        Assert.True(DisplayScaling.TryWindowToLogical(new Vector2(1639, 959), 1280, 720, 2000, 1200, ScalingMode.Integer, out var corner));
        Assert.Equal(new Vector2(1279, 719), corner);
    }

    [Fact]
    public void UiTransform_Fit_1920x1080_Scales1_5NoOffset()
    {
        var transform = DisplayScaling.GetUiTransform(1280, 720, 1920, 1080, ScalingMode.Fit);
        Assert.Equal(new Vector2(960, 540), Vector2.Transform(new Vector2(640, 360), transform));
        Assert.Equal(new Vector2(1920, 1080), Vector2.Transform(new Vector2(1280, 720), transform));
    }

    [Fact]
    public void UiTransform_Fit_4x3Window_OffsetsByLetterboxBar()
    {
        // Destination (0, 150, 1600, 900): scale 1.25, offset (0, 150).
        var transform = DisplayScaling.GetUiTransform(1280, 720, 1600, 1200, ScalingMode.Fit);
        Assert.Equal(new Vector2(0, 150), Vector2.Transform(Vector2.Zero, transform));
        Assert.Equal(new Vector2(1600, 1050), Vector2.Transform(new Vector2(1280, 720), transform));
    }

    [Fact]
    public void UiTransform_Integer_2000x1200_Scale1Centered()
    {
        // Destination (360, 240, 1280, 720): scale 1, offset (360, 240).
        var transform = DisplayScaling.GetUiTransform(1280, 720, 2000, 1200, ScalingMode.Integer);
        Assert.Equal(new Vector2(360, 240), Vector2.Transform(Vector2.Zero, transform));
        Assert.Equal(new Vector2(1640, 960), Vector2.Transform(new Vector2(1280, 720), transform));
    }

    [Fact]
    public void UiTransform_Integer_3840x2160_Scale3()
    {
        var transform = DisplayScaling.GetUiTransform(1280, 720, 3840, 2160, ScalingMode.Integer);
        Assert.Equal(new Vector2(3840, 2160), Vector2.Transform(new Vector2(1280, 720), transform));
    }

    [Fact]
    public void ZeroWindow_ReturnsEmpty()
    {
        Assert.Equal(Rectangle.Empty, DisplayScaling.GetDestinationRectangle(1280, 720, 0, 1080, ScalingMode.Fit));
        Assert.Equal(Rectangle.Empty, DisplayScaling.GetDestinationRectangle(1280, 720, 1920, 0, ScalingMode.Integer));
        Assert.Equal(Rectangle.Empty, DisplayScaling.GetDestinationRectangle(0, 720, 1920, 1080, ScalingMode.Fit));
    }
}
