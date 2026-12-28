// CoreEssentials.Tests/Inputs/InputPointerConversionTests.cs
using CoreEssentials.Inputs;
using CoreEssentials.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.Inputs
{
    /// <summary>
    /// Tests for the pointer-to-logical conversion helpers on <see cref="Input"/>.
    /// The conversion must map window/canvas pixels (the space the raw mouse position is
    /// reported in — on the web this is the canvas drawing-buffer size in device pixels,
    /// which differs from the logical render resolution) into logical render coordinates.
    /// </summary>
    public class InputPointerConversionTests
    {
        [Fact]
        public void TryWindowToLogical_UsesWindowSize_NotViewport()
        {
            // Window is 1920x1080: 16:9 content fills exactly.
            // A pointer at the window center must map to the logical center.
            Assert.True(Input.TryWindowToLogical(
                new Vector2(960, 540), 1280, 720, 1920, 1080, ScalingMode.Fit, out var logical));
            Assert.Equal(new Vector2(640, 360), logical);
        }

        [Fact]
        public void TryWindowToLogical_LetterboxedWindow_RejectsBar()
        {
            // 1600x1200 window (4:3): destination is (0, 150, 1600, 900).
            Assert.False(Input.TryWindowToLogical(
                new Vector2(800, 100), 1280, 720, 1600, 1200, ScalingMode.Fit, out _));
            Assert.True(Input.TryWindowToLogical(
                new Vector2(800, 600), 1280, 720, 1600, 1200, ScalingMode.Fit, out var logical));
            Assert.Equal(new Vector2(640, 360), logical);
        }

        [Fact]
        public void TryWindowToLogical_WebCanvasDevicePixels_MapsToLogical()
        {
            // WebGL scenario: the canvas drawing buffer is 2560x1440 device pixels (CSS
            // 1280x720 at devicePixelRatio 2) while the logical render resolution is
            // 1280x720. A pointer at the canvas center must still map to the logical center.
            Assert.True(Input.TryWindowToLogical(
                new Vector2(1280, 720), 1280, 720, 2560, 1440, ScalingMode.Fit, out var logical));
            Assert.Equal(new Vector2(640, 360), logical);
        }

        [Fact]
        public void TryWindowToLogical_IntegerMode_MapsAndRejectsOutside()
        {
            // 2000x1200 window: destination is (360, 240, 1280, 720) at 1x.
            Assert.False(Input.TryWindowToLogical(
                new Vector2(359, 600), 1280, 720, 2000, 1200, ScalingMode.Integer, out _));
            Assert.True(Input.TryWindowToLogical(
                new Vector2(360, 240), 1280, 720, 2000, 1200, ScalingMode.Integer, out var origin));
            Assert.Equal(Vector2.Zero, origin);
            Assert.True(Input.TryWindowToLogical(
                new Vector2(1639, 959), 1280, 720, 2000, 1200, ScalingMode.Integer, out var corner));
            Assert.Equal(new Vector2(1279, 719), corner);
        }

        [Fact]
        public void TryWindowToLogical_SharedMapping_MatchesDisplayScaling()
        {
            // The MainGame overload delegates to DisplayScaling.TryWindowToLogical with the
            // window client size; verify the shared mapping the game path relies on.
            Assert.True(DisplayScaling.TryWindowToLogical(
                new Vector2(960, 540), 1280, 720, 1920, 1080, ScalingMode.Fit, out var logical));
            Assert.Equal(new Vector2(640, 360), logical);
        }
    }
}