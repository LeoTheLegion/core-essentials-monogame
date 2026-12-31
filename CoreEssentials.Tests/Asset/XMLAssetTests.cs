using System;
using System.IO;
using System.Linq;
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

        private static System.Xml.Linq.XElement ChildByLocalName(System.Xml.Linq.XElement element, string localName)
            => element.Elements().Single(e => e.Name.LocalName == localName);

        [Fact]
        public void Load_WithBase_InheritsAndOverrides()
        {
            const string folder = "XmlInheritance";
            var basePath = WriteAsset(folder, "base.xml", """
                <Effect xmlns="urn:test">
                  <Speed>10</Speed>
                  <Gravity>100</Gravity>
                  <Colors><Start>255,0,0</Start><End>0,0,255</End></Colors>
                </Effect>
                """);
            var childPath = WriteAsset(folder, "child.xml", """
                <Effect Base="base.xml" xmlns="urn:test">
                  <Gravity>700</Gravity>
                  <Colors><End>0,255,0</End></Colors>
                  <Drag>0.6</Drag>
                </Effect>
                """);

            try
            {
                var asset = new XMLAsset(Path.Combine(folder, "child.xml"));
                asset.Load(new MockContentManager());

                var root = System.Xml.Linq.XDocument.Parse(asset.XMLContent!).Root!;
                Assert.Null(root.Attribute("Base"));
                Assert.Equal("10", ChildByLocalName(root, "Speed").Value);
                Assert.Equal("700", ChildByLocalName(root, "Gravity").Value);
                Assert.Equal("0.6", ChildByLocalName(root, "Drag").Value);
                var colors = ChildByLocalName(root, "Colors");
                Assert.Equal("255,0,0", ChildByLocalName(colors, "Start").Value);
                Assert.Equal("0,255,0", ChildByLocalName(colors, "End").Value);
                Assert.Equal(new[] { "Speed", "Gravity", "Colors", "Drag" },
                    root.Elements().Select(e => e.Name.LocalName).ToArray());
            }
            finally
            {
                Cleanup(folder, basePath, childPath);
            }
        }

        [Fact]
        public void Load_WithBase_OverridesKeyedChildrenByAttribute()
        {
            const string folder = "XmlInheritanceKeyed";
            var basePath = WriteAsset(folder, "base.xml", """
                <Prefab Type="GameObjectEntity" Sort="10">
                  <Components>
                    <Component Type="ParticleSystemComponent">
                      <Properties>
                        <Property Name="EffectAsset" Value="Particles/target_shatter.xml" />
                        <Property Name="BurstCount" Value="-1" />
                      </Properties>
                    </Component>
                  </Components>
                </Prefab>
                """);
            var childPath = WriteAsset(folder, "child.xml", """
                <Prefab Base="base.xml" Sort="20">
                  <Components>
                    <Component Type="ParticleSystemComponent">
                      <Properties>
                        <Property Name="BurstCount" Value="42" />
                      </Properties>
                    </Component>
                  </Components>
                </Prefab>
                """);

            try
            {
                var asset = new XMLAsset(Path.Combine(folder, "child.xml"));
                asset.Load(new MockContentManager());

                var root = System.Xml.Linq.XDocument.Parse(asset.XMLContent!).Root!;
                Assert.Equal("20", root.Attribute("Sort")?.Value);
                var properties = root.Element("Components")!.Element("Component")!.Element("Properties")!;
                Assert.Equal("Particles/target_shatter.xml", properties.Elements("Property").Single(p => p.Attribute("Name")?.Value == "EffectAsset").Attribute("Value")?.Value);
                Assert.Equal("42", properties.Elements("Property").Single(p => p.Attribute("Name")?.Value == "BurstCount").Attribute("Value")?.Value);
                Assert.Equal(2, properties.Elements("Property").Count());
            }
            finally
            {
                Cleanup(folder, basePath, childPath);
            }
        }

        [Fact]
        public void Load_WithBaseChain_InheritsTransitively()
        {
            const string folder = "XmlInheritanceChain";
            var grandparentPath = WriteAsset(folder, "grandparent.xml", "<Cfg><A>1</A><B>2</B><C>3</C></Cfg>");
            var parentPath = WriteAsset(folder, "parent.xml", "<Cfg Base=\"grandparent.xml\"><B>20</B></Cfg>");
            var childPath = WriteAsset(folder, "child.xml", "<Cfg Base=\"parent.xml\"><C>30</C></Cfg>");

            try
            {
                var asset = new XMLAsset(Path.Combine(folder, "child.xml"));
                asset.Load(new MockContentManager());

                var root = System.Xml.Linq.XDocument.Parse(asset.XMLContent!).Root!;
                Assert.Equal("1", root.Element("A")?.Value);
                Assert.Equal("20", root.Element("B")?.Value);
                Assert.Equal("30", root.Element("C")?.Value);
            }
            finally
            {
                Cleanup(folder, grandparentPath, parentPath, childPath);
            }
        }

        [Fact]
        public void Load_BaseWithDifferentRootType_Throws()
        {
            const string folder = "XmlInheritanceMismatch";
            var basePath = WriteAsset(folder, "base.xml", "<Effect><Speed>10</Speed></Effect>");
            var childPath = WriteAsset(folder, "child.xml", "<Prefab Base=\"base.xml\" Type=\"GameObjectEntity\" />");

            try
            {
                var asset = new XMLAsset(Path.Combine(folder, "child.xml"));
                Assert.Throws<InvalidOperationException>(() => asset.Load(new MockContentManager()));
            }
            finally
            {
                Cleanup(folder, basePath, childPath);
            }
        }

        [Fact]
        public void Load_BaseCycle_Throws()
        {
            const string folder = "XmlInheritanceCycle";
            var aPath = WriteAsset(folder, "a.xml", "<Cfg Base=\"b.xml\" />");
            var bPath = WriteAsset(folder, "b.xml", "<Cfg Base=\"a.xml\" />");

            try
            {
                var asset = new XMLAsset(Path.Combine(folder, "a.xml"));
                Assert.Throws<InvalidOperationException>(() => asset.Load(new MockContentManager()));
            }
            finally
            {
                Cleanup(folder, aPath, bPath);
            }
        }

        [Fact]
        public void Load_BaseEscapingContent_Throws()
        {
            const string folder = "XmlInheritanceEscape";
            var childPath = WriteAsset(folder, "child.xml", "<Cfg Base=\"../../secret.xml\" />");

            try
            {
                var asset = new XMLAsset(Path.Combine(folder, "child.xml"));
                Assert.Throws<ArgumentException>(() => asset.Load(new MockContentManager()));
            }
            finally
            {
                Cleanup(folder, childPath);
            }
        }

        private static string WriteAsset(string folder, string fileName, string xml)
        {
            var contentDir = System.IO.Path.Combine(AppContext.BaseDirectory, "Content", folder);
            Directory.CreateDirectory(contentDir);
            var path = System.IO.Path.Combine(contentDir, fileName);
            File.WriteAllText(path, xml);
            return path;
        }

        private static void Cleanup(string folder, params string[] paths)
        {
            foreach (var path in paths)
                if (File.Exists(path)) File.Delete(path);
            var dir = System.IO.Path.Combine(AppContext.BaseDirectory, "Content", folder);
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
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
