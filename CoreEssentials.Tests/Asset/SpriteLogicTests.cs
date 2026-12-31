using System;
using System.Reflection;
using CoreEssentials.Assets;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.Asset
{
    /// <summary>
    /// Exercises the pure-logic portions of <see cref="Sprite"/> (metadata-driven size/origin
    /// and frame-sequence building) through its internal test seams, without a GraphicsDevice.
    /// These paths are otherwise uncovered because other tests stub the asset with mocks.
    /// </summary>
    public class SpriteLogicTests
    {
        [Fact]
        public void GetSize_WithoutMetadata_Throws()
        {
            var sprite = new Sprite("sprite.xml");

            Assert.Throws<InvalidOperationException>(() => sprite.GetSize());
        }

        [Fact]
        public void GetSize_Texture2D_DividesTexturePixelsByPixelsPerUnit()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta
                {
                    SourceType = "texture2d",
                    PixelsPerUnit = 10f
                },
                TestTexture = new SizedTexture2DAsset("tex", 120, 340)
            };

            var size = sprite.GetSize();

            Assert.Equal(12f, size.X);
            Assert.Equal(34f, size.Y);
        }

        [Fact]
        public void GetSize_Texture2D_WithoutTexture_Throws()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "texture2d" }
            };

            Assert.Throws<InvalidOperationException>(() => sprite.GetSize());
        }

        [Fact]
        public void GetSize_Texture2D_InvalidPixelsPerUnit_FallsBackToNativePixels()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta
                {
                    SourceType = "texture2d",
                    PixelsPerUnit = 0f
                },
                TestTexture = new SizedTexture2DAsset("tex", 16, 24)
            };

            Assert.Equal(new Vector2(16, 24), sprite.GetSize());
        }

        [Fact]
        public void GetOrigin_WithoutMetadata_Throws()
        {
            var sprite = new Sprite("sprite.xml");

            Assert.Throws<InvalidOperationException>(() => sprite.GetOrigin());
        }

        [Fact]
        public void GetOrigin_Texture2D_NullOrigin_ReturnsZero()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "texture2d", Origin = null }
            };

            Assert.Equal(Vector2.Zero, sprite.GetOrigin());
        }

        [Fact]
        public void GetOrigin_Texture2D_DividesPixelOriginByPixelsPerUnit()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta
                {
                    SourceType = "texture2d",
                    PixelsPerUnit = 10f,
                    Origin = new Sprite.Origin { X = 50f, Y = 70f }
                }
            };

            var origin = sprite.GetOrigin();

            Assert.Equal(5f, origin.X);
            Assert.Equal(7f, origin.Y);
        }

        [Fact]
        public void BuildFrameSequence_Texture2D_SingleFrame()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "texture2d", FrameRate = "30" }
            };

            sprite.TestBuildFrameSequence();

            Assert.Equal(new[] { 0 }, sprite.Frames);
            Assert.Equal(1, sprite.FrameCount);
            Assert.Equal(1f / 30f, sprite.FrameRate, FrameRatePrecision);
        }

        [Fact]
        public void BuildFrameSequence_Texture2D_DefaultFrameRate()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "texture2d", FrameRate = null }
            };

            sprite.TestBuildFrameSequence();

            Assert.Equal(new[] { 0 }, sprite.Frames);
            // No frame rate supplied -> default 10 fps -> 0.1 s per frame.
            Assert.Equal(0.1f, sprite.FrameRate, FrameRatePrecision);
        }

        [Theory]
        [InlineData("0")]   // zero -> falls back to default 10
        [InlineData("-5")]  // negative -> falls back to default 10
        [InlineData("abc")] // unparseable -> falls back to default 10
        public void BuildFrameSequence_InvalidFrameRate_FallsBackToDefault(string frameRate)
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "texture2d", FrameRate = frameRate }
            };

            sprite.TestBuildFrameSequence();

            Assert.Equal(0.1f, sprite.FrameRate, FrameRatePrecision);
        }

        [Fact]
        public void BuildFrameSequence_SpriteSheet_ParsesFramesList()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet", Frames = "0, 1,2" }
            };

            sprite.TestBuildFrameSequence();

            Assert.Equal(new[] { 0, 1, 2 }, sprite.Frames);
            Assert.Equal(3, sprite.FrameCount);
        }

        [Fact]
        public void BuildFrameSequence_SpriteSheet_SkipsUnparseableEntries()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet", Frames = "1,x,3" }
            };

            sprite.TestBuildFrameSequence();

            Assert.Equal(new[] { 1, 3 }, sprite.Frames);
        }

        [Fact]
        public void BuildFrameSequence_SpriteSheet_NoFrames_UsesExplicitFrame()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet", Frames = null, Frame = 4 }
            };

            sprite.TestBuildFrameSequence();

            Assert.Equal(new[] { 4 }, sprite.Frames);
        }

        [Fact]
        public void BuildFrameSequence_SpriteSheet_NoFramesNoFrame_UsesZero()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet", Frames = null, Frame = null }
            };

            sprite.TestBuildFrameSequence();

            Assert.Equal(new[] { 0 }, sprite.Frames);
        }

        [Fact]
        public void BuildFrameSequence_SetsFrameRateFromParsedValue()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet", Frames = "0", FrameRate = "20" }
            };

            sprite.TestBuildFrameSequence();

            Assert.Equal(1f / 20f, sprite.FrameRate, FrameRatePrecision);
        }

        [Fact]
        public void DrawFrame_WithoutMetadata_Throws()
        {
            var sprite = new Sprite("sprite.xml");

            Assert.Throws<InvalidOperationException>(() =>
                sprite.DrawFrame(null!, Vector2.Zero, 0, Color.White, new SpriteDrawOptions()));
        }

        [Fact]
        public void DrawFrame_UnknownSourceType_Throws()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "video" }
            };

            var ex = Assert.Throws<InvalidOperationException>(() =>
                sprite.DrawFrame(null!, Vector2.Zero, 0, Color.White, new SpriteDrawOptions()));

            Assert.Contains("Unknown source type", ex.Message);
        }

        [Fact]
        public void DrawFrame_SpriteSheetWithoutSheet_Throws()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet" },
                TestFrames = new[] { 0 }
            };

            Assert.Throws<InvalidOperationException>(() =>
                sprite.DrawFrame(null!, Vector2.Zero, 0, Color.White, new SpriteDrawOptions()));
        }

        [Fact]
        public void DrawFrame_SpriteSheetEmptyFrames_Throws()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet" },
                TestSpriteSheet = new SpriteSheet("sheet.xml"),
                TestFrames = Array.Empty<int>()
            };

            Assert.Throws<InvalidOperationException>(() =>
                sprite.DrawFrame(null!, Vector2.Zero, 0, Color.White, new SpriteDrawOptions()));
        }

        [Fact]
        public void DrawFrame_SpriteSheetFrameOutOfRange_Throws()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet" },
                TestSpriteSheet = new SpriteSheet("sheet.xml"),
                TestFrames = new[] { 0, 1 }
            };

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                sprite.DrawFrame(null!, Vector2.Zero, 2, Color.White, new SpriteDrawOptions()));
        }

        [Fact]
        public void DrawFrame_Texture2DWithoutTexture_Throws()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "texture2d" }
            };

            Assert.Throws<InvalidOperationException>(() =>
                sprite.DrawFrame(null!, Vector2.Zero, 0, Color.White, new SpriteDrawOptions()));
        }

        [Fact]
        public void GetSize_SpriteSheetWithSheet_ReturnsFrameSize()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet" },
                TestSpriteSheet = new SpriteSheet("sheet.xml")
            };
            typeof(SpriteSheet).GetField("_frames", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .SetValue(sprite.TestSpriteSheet, new[] { new Rectangle(0, 0, 16, 24) });

            Assert.Equal(new Vector2(16, 24), sprite.GetSize());
        }

        [Fact]
        public void GetSize_SpriteSheet_DividesFramePixelsByPixelsPerUnit()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet", PixelsPerUnit = 2f },
                TestSpriteSheet = new SpriteSheet("sheet.xml")
            };
            typeof(SpriteSheet).GetField("_frames", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .SetValue(sprite.TestSpriteSheet, new[] { new Rectangle(0, 0, 16, 24) });

            Assert.Equal(new Vector2(8, 12), sprite.GetSize());
        }

        [Fact]
        public void GetOrigin_SpriteSheetWithSheet_ReturnsFrameOrigin()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet" },
                TestSpriteSheet = new SpriteSheet("sheet.xml")
            };
            var metaType = typeof(SpriteSheet).GetNestedType("SpriteSheetMetadata", System.Reflection.BindingFlags.NonPublic)!;
            var meta = Activator.CreateInstance(metaType);
            var originType = typeof(SpriteSheet).GetNestedType("Origin", System.Reflection.BindingFlags.NonPublic)!;
            var origin = Activator.CreateInstance(originType);
            originType.GetProperty("X")!.SetValue(origin, 3f);
            originType.GetProperty("Y")!.SetValue(origin, 4f);
            metaType.GetProperty("Origin")!.SetValue(meta, origin);
            typeof(SpriteSheet).GetField("_metaData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .SetValue(sprite.TestSpriteSheet, meta);

            Assert.Equal(new Vector2(3, 4), sprite.GetOrigin());
        }

        [Fact]
        public void GetOrigin_SpriteSheet_DividesFrameOriginByPixelsPerUnit()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "spritesheet", PixelsPerUnit = 2f },
                TestSpriteSheet = new SpriteSheet("sheet.xml")
            };
            var metaType = typeof(SpriteSheet).GetNestedType("SpriteSheetMetadata", System.Reflection.BindingFlags.NonPublic)!;
            var meta = Activator.CreateInstance(metaType);
            var originType = typeof(SpriteSheet).GetNestedType("Origin", System.Reflection.BindingFlags.NonPublic)!;
            var origin = Activator.CreateInstance(originType);
            originType.GetProperty("X")!.SetValue(origin, 4f);
            originType.GetProperty("Y")!.SetValue(origin, 6f);
            metaType.GetProperty("Origin")!.SetValue(meta, origin);
            typeof(SpriteSheet).GetField("_metaData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .SetValue(sprite.TestSpriteSheet, meta);

            Assert.Equal(new Vector2(2, 3), sprite.GetOrigin());
        }

        [Fact]
        public void Load_NonXmlName_ThrowsUnsupportedFormat()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => new Sprite("sprite.png").Load(new MockContentManager()));

            Assert.Contains("Unsupported sprite data format", ex.Message);
        }

        [Fact]
        public void Load_NullContentManager_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new Sprite("sprite.xml").Load(null!));
        }

        [Fact]
        public void Unload_ClearsMetadataAndFrames()
        {
            var sprite = new Sprite("sprite.xml")
            {
                TestMetaData = new Sprite.SpriteMeta { SourceType = "texture2d" },
                TestFrames = new[] { 0 }
            };

            sprite.Unload(new MockContentManager());

            Assert.Null(sprite.Frames);
            Assert.Throws<InvalidOperationException>(() => sprite.GetSize());
        }

        // Number of decimal places to ignore when comparing computed frame-rate floats.
        private const int FrameRatePrecision = 5;

        /// <summary>Texture2DAsset double reporting fixed pixel dimensions without a device.</summary>
        private sealed class SizedTexture2DAsset : Texture2DAsset
        {
            private readonly int _width;
            private readonly int _height;

            public SizedTexture2DAsset(string name, int width, int height) : base(name)
            {
                _width = width;
                _height = height;
            }

            public override int Width => _width;
            public override int Height => _height;
        }

        [Fact]
        public void Texture_SpritesheetSprite_ReturnsSheetTextureAsset()
        {
            var sheetTexture = new Texture2DAsset("sheet_texture");
            var sheet = new SpriteSheet("sheet.xml");
            typeof(SpriteSheet).GetField("_texture", BindingFlags.NonPublic | BindingFlags.Instance)!
                .SetValue(sheet, sheetTexture);
            var sprite = new Sprite("sprite.xml") { TestSpriteSheet = sheet };

            Assert.Same(sheetTexture, sprite.Texture);
        }

        [Fact]
        public void Texture_SpritesheetSpriteWithoutTexture_ReturnsNull()
        {
            var sprite = new Sprite("sprite.xml") { TestSpriteSheet = new SpriteSheet("sheet.xml") };

            Assert.Null(sprite.Texture);
        }
    }
}
