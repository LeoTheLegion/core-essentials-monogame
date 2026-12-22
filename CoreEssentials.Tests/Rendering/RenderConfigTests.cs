using System;
using CoreEssentials.Assets;
using CoreEssentials.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.Rendering
{
    public class RenderConfigTests
    {
        [Fact]
        public void CreateDefault_Returns1280x720Fit()
        {
            var config = RenderConfig.CreateDefault();

            Assert.Equal(new Point(1280, 720), config.RenderResolution);
            Assert.Equal(ScalingMode.Fit, config.ScalingMode);
        }

        [Fact]
        public void LoadFromXml_ParsesResolutionAndMode()
        {
            var config = RenderConfig.LoadFromXml(
                "<RenderConfig><RenderResolution width=\"1920\" height=\"1080\" /><ScalingMode>Integer</ScalingMode></RenderConfig>");

            Assert.Equal(new Point(1920, 1080), config.RenderResolution);
            Assert.Equal(ScalingMode.Integer, config.ScalingMode);
        }

        [Fact]
        public void LoadFromXml_MissingResolution_UsesDefaults()
        {
            var config = RenderConfig.LoadFromXml("<RenderConfig><ScalingMode>Fit</ScalingMode></RenderConfig>");

            Assert.Equal(new Point(1280, 720), config.RenderResolution);
            Assert.Equal(ScalingMode.Fit, config.ScalingMode);
        }

        [Fact]
        public void LoadFromXml_MissingScalingMode_DefaultsToFit()
        {
            var config = RenderConfig.LoadFromXml("<RenderConfig><RenderResolution width=\"800\" height=\"600\" /></RenderConfig>");

            Assert.Equal(new Point(800, 600), config.RenderResolution);
            Assert.Equal(ScalingMode.Fit, config.ScalingMode);
        }

        [Fact]
        public void LoadFromXml_UnparseableDimensions_FallBackToDefaults()
        {
            var config = RenderConfig.LoadFromXml(
                "<RenderConfig><RenderResolution width=\"wide\" height=\"tall\" /></RenderConfig>");

            Assert.Equal(new Point(1280, 720), config.RenderResolution);
        }

        [Fact]
        public void LoadFromXml_NonPositiveDimension_Throws()
        {
            Assert.Throws<FormatException>(() => RenderConfig.LoadFromXml(
                "<RenderConfig><RenderResolution width=\"0\" height=\"720\" /></RenderConfig>"));
        }

        [Fact]
        public void LoadFromXml_UnknownScalingMode_Throws()
        {
            var ex = Assert.Throws<FormatException>(() => RenderConfig.LoadFromXml(
                "<RenderConfig><ScalingMode>Stretch</ScalingMode></RenderConfig>"));

            Assert.Contains("Stretch", ex.Message);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void LoadFromXml_EmptyInput_Throws(string xml)
        {
            Assert.Throws<FormatException>(() => RenderConfig.LoadFromXml(xml));
        }

        [Fact]
        public void LoadFromXml_WrongRootElement_Throws()
        {
            Assert.Throws<FormatException>(() => RenderConfig.LoadFromXml("<Config />"));
        }

        [Fact]
        public void LoadFromAsset_ParsesLoadedXml()
        {
            var contentDir = System.IO.Path.Combine(AppContext.BaseDirectory, "Content");
            System.IO.Directory.CreateDirectory(contentDir);
            System.IO.File.WriteAllText(System.IO.Path.Combine(contentDir, "RenderConfigTest.xml"),
                "<RenderConfig><RenderResolution width=\"640\" height=\"480\" /><ScalingMode>Integer</ScalingMode></RenderConfig>");
            AssetManager.Init(new MockContentManager());

            var config = RenderConfig.LoadFromAsset("RenderConfigTest.xml");

            Assert.Equal(new Point(640, 480), config.RenderResolution);
            Assert.Equal(ScalingMode.Integer, config.ScalingMode);
        }
    }
}
