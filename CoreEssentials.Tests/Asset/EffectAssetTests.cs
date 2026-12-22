using System;
using CoreEssentials.Assets;
using Xunit;
using Microsoft.Xna.Framework.Graphics; // Required for Effect
using System.Runtime.CompilerServices; // Required for RuntimeHelpers

namespace CoreEssentials.Tests.Asset
{
    public class EffectAssetTests
    {
        private const string TestEffectName = "TestEffect";

        [Fact]
        public void Constructor_SetsNameCorrectly()
        {
            // Arrange & Act
            var effectAsset = new EffectAsset(TestEffectName);

            // Assert
            Assert.Equal(TestEffectName, effectAsset.Name);
        }

        [Fact]
        public void Load_NullContentManager_ThrowsArgumentNullException()
        {
            // Arrange
            var effectAsset = new EffectAsset(TestEffectName);

            // Act & Assert
            Assert.Throws<ArgumentNullException>("contentManager", () => effectAsset.Load(null!));
        }

        [Fact]
        public void Unload_NullContentManager_ThrowsArgumentNullException()
        {
            // Arrange
            var effectAsset = new EffectAsset(TestEffectName);
            // To test Unload, the asset might need to be "loaded" first,
            // or the Unload method designed to handle an uninitialized effect.
            // For this basic test, we assume Unload can be called.
            // If Load must be called first, this test needs a mock content manager.

            // Act & Assert
            Assert.Throws<ArgumentNullException>("contentManager", () => effectAsset.Unload(null!));
        }

        [Fact]
        public void Load_ValidContentManager_SetsEffectProperty()
        {
            // Arrange
            var mockContentManager = new MockContentManager();
            var effectAsset = new EffectAsset(TestEffectName);

            // Act
            effectAsset.Load(mockContentManager);

            // Assert
            Assert.NotNull(effectAsset.Effect);
            Assert.True(mockContentManager.IsLoaded(TestEffectName));
        }

        [Fact]
        public void Unload_ValidContentManager_ClearsEffectProperty()
        {
            // Arrange
            var mockContentManager = new MockContentManager();
            var effectAsset = new EffectAsset(TestEffectName);
            effectAsset.Load(mockContentManager); // Load first

            // Act
            effectAsset.Unload(mockContentManager);

            // Assert
            Assert.Null(effectAsset.Effect);
            Assert.True(mockContentManager.IsUnloaded(TestEffectName));
        }
    }
}
