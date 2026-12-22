using System;
using CoreEssentials.Assets;
using Xunit;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace CoreEssentials.Tests
{
    public class Texture2DAssetTests
    {
        [Fact]
        public void Constructor_SetsName()
        {
            var asset = new Texture2DAsset("test.png");
            Assert.Equal("test.png", asset.Name);
        }

        [Fact]
        public void Load_ThrowsIfContentManagerNull()
        {
            var asset = new MockTexture2DAsset("test.png");
            Assert.Throws<ArgumentNullException>(() => asset.Load(null!));
        }

        [Fact]
        public void Unload_ThrowsIfContentManagerNull()
        {
            var asset = new MockTexture2DAsset("test.png");
            Assert.Throws<ArgumentNullException>(() => asset.Unload(null!));
        }

        [Fact]
        public void Load_RealAsset_LoadsTextureFromContentManager()
        {
            var asset = new Texture2DAsset("test.png");
            var mockContentManager = new MockContentManager();
            mockContentManager.AddAsset<Texture2D>("test.png", FakeTexture2D.Instance);

            asset.Load(mockContentManager);

            Assert.Same(FakeTexture2D.Instance, asset.Texture);
            Assert.True(mockContentManager.IsLoaded("test.png"));
        }

        [Fact]
        public void Load_RealAsset_NullContentManager_Throws()
        {
            var asset = new Texture2DAsset("test.png");

            Assert.Throws<ArgumentNullException>(() => asset.Load(null!));
        }

        [Fact]
        public void Unload_RealAsset_NullContentManager_Throws()
        {
            var asset = new Texture2DAsset("test.png");

            Assert.Throws<ArgumentNullException>(() => asset.Unload(null!));
        }

        [Fact]
        public void Unload_BeforeLoad_DoesNotCallContentManager()
        {
            var asset = new Texture2DAsset("test.png");
            var mockContentManager = new MockContentManager();

            asset.Unload(mockContentManager);

            Assert.False(mockContentManager.IsUnloaded("test.png"));
        }

        [Fact]
        public void WidthHeight_BeforeLoad_AreZero()
        {
            var asset = new Texture2DAsset("test.png");

            Assert.Equal(0, asset.Width);
            Assert.Equal(0, asset.Height);
        }

        // Skip the problematic tests that require MonoGame's GraphicsDevice
        // These tests should be moved to integration tests
    }

    public class MockTexture2DAsset : Texture2DAsset
    {
        public MockTexture2DAsset(string name) : base(name)
        {
        }

        public override void Load(IContentManager contentManager)
        {
            if (contentManager == null) throw new ArgumentNullException(nameof(contentManager));
            
            // Just store a flag that we've loaded, don't try to create a real texture
            _isLoaded = true;
        }
        
        public override void Unload(IContentManager contentManager)
        {
            if (contentManager == null) throw new ArgumentNullException(nameof(contentManager));
            
            _isLoaded = false;
        }
        
        private bool _isLoaded;
        
        // Override the Texture property to return our fake texture for testing
        public new Texture2D Texture => _isLoaded ? FakeTexture2D.Instance : null!;
        
        public bool IsLoaded => _isLoaded;
    }

    // A static holder for a fake Texture2D instance that doesn't actually create a real Texture2D
    // This avoids GraphicsDevice requirements completely
    public static class FakeTexture2D
    {
        // Using null is dangerous as it might lead to NullReferenceExceptions.
        // Instead, use reflection to instantiate a Texture2D without calling its constructor.
        // This is a special case for testing only, not for production code.
        public static readonly Texture2D Instance = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
    }
}
