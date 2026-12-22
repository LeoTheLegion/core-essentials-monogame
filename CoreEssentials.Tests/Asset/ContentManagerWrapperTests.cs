using System;
using CoreEssentials.Assets;
using Microsoft.Xna.Framework.Content;
using Xunit;

namespace CoreEssentials.Tests.Asset
{
    public class ContentManagerWrapperTests
    {
        [Fact]
        public void Constructor_NullContentManager_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new ContentManagerWrapper(null!));
        }

        [Fact]
        public void Load_NullAssetName_Throws()
        {
            var wrapper = new ContentManagerWrapper(new ContentManager(new Microsoft.Xna.Framework.GameServiceContainer(), "Content"));

            Assert.Throws<ArgumentException>(() => wrapper.Load<object>(null!));
        }

        [Fact]
        public void Load_EmptyAssetName_Throws()
        {
            var wrapper = new ContentManagerWrapper(new ContentManager(new Microsoft.Xna.Framework.GameServiceContainer(), "Content"));

            Assert.Throws<ArgumentException>(() => wrapper.Load<object>(""));
        }

        [Fact]
        public void Unload_NullAssetName_Throws()
        {
            var wrapper = new ContentManagerWrapper(new ContentManager(new Microsoft.Xna.Framework.GameServiceContainer(), "Content"));

            Assert.Throws<ArgumentException>(() => wrapper.Unload(null!));
        }

        [Fact]
        public void Unload_EmptyAssetName_Throws()
        {
            var wrapper = new ContentManagerWrapper(new ContentManager(new Microsoft.Xna.Framework.GameServiceContainer(), "Content"));

            Assert.Throws<ArgumentException>(() => wrapper.Unload(""));
        }
    }
}
