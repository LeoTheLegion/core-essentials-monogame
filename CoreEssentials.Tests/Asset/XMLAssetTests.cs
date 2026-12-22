using System;
using CoreEssentials.Assets;
using Xunit;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Audio;

namespace CoreEssentials.Tests
{
    public class XMLAssetTests
    {
        [Fact]
        public void Constructor_SetsName()
        {
            var asset = new XMLAsset("test.xml");
            Assert.Equal("test.xml", asset.Name);
        }

        [Fact]
        public void Load_ThrowsIfContentManagerNull()
        {
            var asset = new XMLAsset("test.xml");
            Assert.Throws<ArgumentNullException>(() => asset.Load(null!));
        }

        [Fact]
        public void Unload_ThrowsIfContentManagerNull()
        {
            var asset = new XMLAsset("test.xml");
            Assert.Throws<ArgumentNullException>(() => asset.Unload(null!));
        }

        [Fact]
        public void Load_ReadsXmlContent()
        {
            // Arrange
            var tempFile = System.IO.Path.GetTempFileName();
            System.IO.File.WriteAllText(tempFile, "<root>test</root>");
            var assetName = System.IO.Path.GetFileName(tempFile);
            var asset = new XMLAsset(assetName);
            var mockManager = new MockContentManager();
            var exePath = AppContext.BaseDirectory;
            var contentDir = System.IO.Path.Combine(exePath, "Content");
            System.IO.Directory.CreateDirectory(contentDir);
            var destPath = System.IO.Path.Combine(contentDir, assetName);
            System.IO.File.Copy(tempFile, destPath, true);

            // Act
            asset.Load(mockManager);

            // Assert
            Assert.Equal("<root>test</root>", asset.XMLContent);

            // Cleanup
            System.IO.File.Delete(tempFile);
            System.IO.File.Delete(destPath);
        }

        [Fact]
        public void Load_PathTraversalName_ThrowsArgumentException()
        {
            var asset = new XMLAsset(@"..\..\secret.xml");
            var mockManager = new MockContentManager();

            Assert.Throws<ArgumentException>(() => asset.Load(mockManager));
        }

        [Fact]
        public void Load_AbsolutePathName_ThrowsArgumentException()
        {
            var asset = new XMLAsset(System.IO.Path.GetFullPath("secret.xml"));
            var mockManager = new MockContentManager();

            Assert.Throws<ArgumentException>(() => asset.Load(mockManager));
        }

        [Fact]
        public void Unload_ClearsXmlContent()
        {
            var asset = new XMLAsset("test.xml");
            var mockManager = new MockContentManager();
            // Simulate loaded content
            typeof(XMLAsset).GetField("_xmlContent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(asset, "abc");
            asset.Unload(mockManager);
            Assert.Null(asset.XMLContent);
        }
    }
}
