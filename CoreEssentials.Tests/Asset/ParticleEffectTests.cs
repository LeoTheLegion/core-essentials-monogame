using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CoreEssentials.Assets;
using CoreEssentials.Tests;
using CoreEssentials.Utils;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.Asset
{
    public class ParticleEffectTests
    {
        private const string SampleXml = """
            <ParticleEffectData xmlns="https://schemas.coreessentials.monogame/2025/particleeffect">
              <Texture>Particles/shard</Texture>
              <MaxParticles>120</MaxParticles>
              <BurstCount>24</BurstCount>
              <LifetimeMin>0.35</LifetimeMin>
              <LifetimeMax>0.7</LifetimeMax>
              <SpeedMin>120</SpeedMin>
              <SpeedMax>280</SpeedMax>
              <SpreadDegrees>360</SpreadDegrees>
              <Gravity>420</Gravity>
              <Drag>1.2</Drag>
              <StartSize>14</StartSize>
              <EndSize>0</EndSize>
              <StartColor>255,240,200</StartColor>
              <MidColor>240,120,40,200</MidColor>
              <EndColor>120,40,20,0</EndColor>
            </ParticleEffectData>
            """;

        private static ParticleEffect EffectFromXml()
        {
            var effect = new ParticleEffect("shatter.xml");
            effect.TestData = SafeXml.DeserializeWithNamespaces(
                typeof(ParticleEffectDataXml), SampleXml,
                "https://schemas.coreessentials.monogame/2025/particleeffect",
                "http://schemas.coreessentials.monogame/2025/particleeffect") as ParticleEffectDataXml
                ?? throw new InvalidOperationException("Sample XML did not deserialize.");
            return effect;
        }

        [Fact]
        public void UnloadedEffect_ExposesDefaults()
        {
            var effect = new ParticleEffect("shatter.xml");

            Assert.Equal(64, effect.MaxParticles);
            Assert.Equal(16, effect.BurstCount);
            Assert.Equal(0f, effect.Gravity);
            Assert.Equal(0f, effect.Drag);
        }

        [Fact]
        public void Xml_MapsAllFields()
        {
            var effect = EffectFromXml();

            Assert.Equal(120, effect.MaxParticles);
            Assert.Equal(24, effect.BurstCount);
            Assert.Equal(0.35f, effect.LifetimeMin);
            Assert.Equal(0.7f, effect.LifetimeMax);
            Assert.Equal(120f, effect.SpeedMin);
            Assert.Equal(280f, effect.SpeedMax);
            Assert.Equal(360f, effect.SpreadDegrees);
            Assert.Equal(420f, effect.Gravity);
            Assert.Equal(1.2f, effect.Drag);
        }

        [Fact]
        public void SampleSize_LerpsAndClamps()
        {
            var effect = EffectFromXml();

            Assert.Equal(14f, effect.SampleSize(0f));
            Assert.Equal(7f, effect.SampleSize(0.5f));
            Assert.Equal(0f, effect.SampleSize(1f));
            Assert.Equal(14f, effect.SampleSize(-1f));
            Assert.Equal(0f, effect.SampleSize(2f));
        }

        [Fact]
        public void SampleColor_WithMidColor_HitsEachStop()
        {
            var effect = EffectFromXml();

            Assert.Equal(new Color(255, 240, 200, 255), effect.SampleColor(0f));
            Assert.Equal(new Color(240, 120, 40, 200), effect.SampleColor(0.5f));
            Assert.Equal(new Color(120, 40, 20, 0), effect.SampleColor(1f));
        }

        [Fact]
        public void SampleColor_WithoutMidColor_BlendsStartToEnd()
        {
            var effect = new ParticleEffect("plain.xml");
            effect.TestData = new ParticleEffectDataXml
            {
                StartColor = "255,0,0",
                EndColor = "0,0,255",
            };

            var mid = effect.SampleColor(0.5f);
            Assert.Equal(127, mid.R); // Color.Lerp truncates 127.5 → 127.
            Assert.Equal(0, mid.G);
            Assert.Equal(127, mid.B);
        }

        [Fact]
        public void Curves_BeforeLoad_Throw()
        {
            var effect = new ParticleEffect("shatter.xml");

            Assert.Throws<InvalidOperationException>(() => effect.SampleSize(0.5f));
            Assert.Throws<InvalidOperationException>(() => effect.SampleColor(0.5f));
        }

        [Fact]
        public void Load_NonXmlExtension_Throws()
        {
            var effect = new ParticleEffect("shard.png");

            Assert.Throws<InvalidOperationException>(() => effect.Load(new NoopContentManager()));
        }

        [Fact]
        public void Load_NullContentManager_Throws()
        {
            var effect = new ParticleEffect("shatter.xml");

            Assert.Throws<ArgumentNullException>(() => effect.Load(null!));
        }

        [Fact]
        public void Load_ValidXmlAndTexture_MapsData_AndLoadsTexture()
        {
            var content = InitAssetManager();
            var texture = SeedTexture("Particles/shard");
            SeedXml("shatter.xml", SampleXml);

            var effect = new ParticleEffect("shatter.xml");
            effect.Load(content);

            Assert.Equal(120, effect.MaxParticles);
            Assert.Equal(420f, effect.Gravity);
            Assert.Equal(1.2f, effect.Drag);
            Assert.Same(texture, effect.Texture);
        }

        [Fact]
        public void Load_MissingXmlContent_Throws()
        {
            var content = InitAssetManager();
            SeedXml("empty.xml", null);

            var effect = new ParticleEffect("empty.xml");

            Assert.Throws<InvalidOperationException>(() => effect.Load(content));
        }

        [Fact]
        public void Load_MalformedXml_PropagatesXmlException()
        {
            var content = InitAssetManager();
            SeedXml("broken.xml", "<ParticleEffectData>");

            var effect = new ParticleEffect("broken.xml");

            // Serializer failures surface as InvalidOperationException and bypass the
            // non-InvalidOperationException wrap branch in ParticleEffect.Load.
            var ex = Assert.Throws<InvalidOperationException>(() => effect.Load(content));
            Assert.Contains("There is an error in XML document", ex.Message);
        }

        [Fact]
        public void Load_WithoutTextureElement_DoesNotLoadTexture()
        {
            var content = InitAssetManager();
            SeedXml("notexture.xml", """
                <ParticleEffectData xmlns="https://schemas.coreessentials.monogame/2025/particleeffect">
                  <MaxParticles>32</MaxParticles>
                </ParticleEffectData>
                """);

            var effect = new ParticleEffect("notexture.xml");
            effect.Load(content);

            Assert.Equal(32, effect.MaxParticles);
            Assert.Null(effect.Texture);
        }

        [Fact]
        public void SampleColor_MissingColors_FallsBackToWhite()
        {
            var effect = new ParticleEffect("plain.xml");
            effect.TestData = new ParticleEffectDataXml();

            Assert.Equal(Color.White, effect.SampleColor(0f));
        }

        [Fact]
        public void Unload_WithTexture_UnloadsIt_AndRestoresDefaults()
        {
            var content = InitAssetManager();
            var texture = SeedTexture("Particles/unload_shard");

            var effect = new ParticleEffect("shatter.xml")
            {
                TestData = new ParticleEffectDataXml { MaxParticles = 120 },
                TestTexture = texture,
            };

            effect.Unload(content);

            Assert.Null(effect.Texture);
            Assert.Equal(64, effect.MaxParticles);
            Assert.True(content.IsUnloaded("Particles/unload_shard"));
        }

        [Fact]
        public void Unload_WithoutTexture_ClearsDataOnly()
        {
            var effect = new ParticleEffect("shatter.xml")
            {
                TestData = new ParticleEffectDataXml { MaxParticles = 120 },
            };

            effect.Unload(new NoopContentManager());

            Assert.Null(effect.Texture);
            Assert.Equal(64, effect.MaxParticles);
        }

        // AssetManager caches by "name_TypeName", so seed a pre-built asset straight
        // into its cache to drive ParticleEffect.Load without touching the filesystem.
        private static void SeedAsset<T>(T asset) where T : CoreEssentials.Assets.Asset
        {
            var type = typeof(AssetManager);
            var loaded = (Dictionary<string, CoreEssentials.Assets.Asset>)type
                .GetField("assetsLoaded", BindingFlags.NonPublic | BindingFlags.Static)!
                .GetValue(null)!;
            var counts = (Dictionary<string, int>)type
                .GetField("countOfObjectsUsingAsset", BindingFlags.NonPublic | BindingFlags.Static)!
                .GetValue(null)!;
            string key = asset.Name + "_" + typeof(T).Name;
            loaded[key] = asset;
            counts[key] = 1;
        }

        private static void SeedXml(string name, string? xmlContent)
        {
            var xml = new XMLAsset(name);
            typeof(XMLAsset).GetField("_xmlContent", BindingFlags.NonPublic | BindingFlags.Instance)!
                .SetValue(xml, xmlContent);
            SeedAsset(xml);
        }

        private static Texture2DAsset SeedTexture(string name)
        {
            var texture = new Texture2DAsset(name);
            typeof(Texture2DAsset).GetField("_texture2D", BindingFlags.NonPublic | BindingFlags.Instance)!
                .SetValue(texture, FakeTexture2D.Instance);
            SeedAsset(texture);
            return texture;
        }

        private static MockContentManager InitAssetManager()
        {
            var content = new MockContentManager();
            AssetManager.Init(content);
            return content;
        }

        private sealed class NoopContentManager : IContentManager
        {
            public T Load<T>(string assetName) => default!;
            public void Unload(string assetName) { }
        }
    }
}
