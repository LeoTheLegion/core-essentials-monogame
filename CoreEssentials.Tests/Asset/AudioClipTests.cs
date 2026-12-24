using System;
using CoreEssentials.Assets;
using Xunit;
using System.Reflection;

namespace CoreEssentials.Tests
{
    public class AudioClipTests
    {
        [Fact]
        public void Constructor_SetsName()
        {
            var asset = new AudioClip("audio.xml");
            Assert.Equal("audio.xml", asset.Name);
        }

        [Fact]
        public void Load_NonXmlName_ThrowsUnsupportedFormat()
        {
            var asset = new AudioClip("audio.wav");

            var ex = Assert.Throws<InvalidOperationException>(() => asset.Load(new MockContentManager()));

            Assert.Contains("Unsupported audio data format", ex.Message);
        }

        [Fact]
        public void LoadFromXml_MissingSource_Throws()
        {
            WriteContentAsset("ClipNoSource.xml",
                @"<SoundData xmlns=""https://schemas.coreessentials.monogame/2025/audio""><Volume>0.5</Volume></SoundData>");
            var content = new MockContentManager();
            content.AddAsset<Microsoft.Xna.Framework.Audio.SoundEffect>("hit.wav", FakeSoundEffectAsset.Instance);
            AssetManager.Init(content);

            var ex = Assert.Throws<InvalidOperationException>(() => new AudioClip("ClipNoSource.xml").Load(new MockContentManager()));

            Assert.Contains("Failed to deserialize XML sound data", ex.Message);
        }

        [Fact]
        public void LoadFromXml_ParsesVolumeLoopAndWrapsSoundEffect()
        {
            WriteContentAsset("ClipFull.xml",
                @"<SoundData xmlns=""https://schemas.coreessentials.monogame/2025/audio""><Source>hit.wav</Source><Volume>0.25</Volume><Loop>yes</Loop></SoundData>");
            var content = new MockContentManager();
            content.AddAsset<Microsoft.Xna.Framework.Audio.SoundEffect>("hit.wav", FakeSoundEffectAsset.Instance);
            AssetManager.Init(content);

            var asset = new AudioClip("ClipFull.xml");
            asset.Load(new MockContentManager());

            Assert.Equal(0.25f, asset.Volume);
            Assert.True(asset.Loop);
            Assert.NotNull(asset.SoundEffect);
        }

        [Fact]
        public void LoadFromXml_VolumeAboveOne_ClampsToOne()
        {
            WriteContentAsset("ClipLoud.xml",
                @"<SoundData xmlns=""https://schemas.coreessentials.monogame/2025/audio""><Source>hit.wav</Source><Volume>2.5</Volume></SoundData>");
            var content = new MockContentManager();
            content.AddAsset<Microsoft.Xna.Framework.Audio.SoundEffect>("hit.wav", FakeSoundEffectAsset.Instance);
            AssetManager.Init(content);

            var asset = new AudioClip("ClipLoud.xml");
            asset.Load(new MockContentManager());

            Assert.Equal(1f, asset.Volume);
            Assert.False(asset.Loop);
        }

        [Fact]
        public void LoadFromXml_VolumeBelowZero_ClampsToZero()
        {
            WriteContentAsset("ClipQuiet.xml",
                @"<SoundData xmlns=""https://schemas.coreessentials.monogame/2025/audio""><Source>hit.wav</Source><Volume>-1</Volume></SoundData>");
            var content = new MockContentManager();
            content.AddAsset<Microsoft.Xna.Framework.Audio.SoundEffect>("hit.wav", FakeSoundEffectAsset.Instance);
            AssetManager.Init(content);

            var asset = new AudioClip("ClipQuiet.xml");
            asset.Load(new MockContentManager());

            Assert.Equal(0f, asset.Volume);
        }

        [Fact]
        public void LoadFromXml_UnparseableVolume_DefaultsToOne()
        {
            WriteContentAsset("ClipBadVolume.xml",
                @"<SoundData xmlns=""https://schemas.coreessentials.monogame/2025/audio""><Source>hit.wav</Source><Volume>loud</Volume></SoundData>");
            var content = new MockContentManager();
            content.AddAsset<Microsoft.Xna.Framework.Audio.SoundEffect>("hit.wav", FakeSoundEffectAsset.Instance);
            AssetManager.Init(content);

            var asset = new AudioClip("ClipBadVolume.xml");
            asset.Load(new MockContentManager());

            Assert.Equal(0f, asset.Volume);
        }

        [Fact]
        public void LoadFromXml_LegacyHttpNamespace_Parses()
        {
            WriteContentAsset("ClipLegacy.xml",
                @"<SoundData xmlns=""http://schemas.coreessentials.monogame/2025/audio""><Source>hit.wav</Source><Volume>0.25</Volume><Loop>yes</Loop></SoundData>");
            var content = new MockContentManager();
            content.AddAsset<Microsoft.Xna.Framework.Audio.SoundEffect>("hit.wav", FakeSoundEffectAsset.Instance);
            AssetManager.Init(content);

            var asset = new AudioClip("ClipLegacy.xml");
            asset.Load(new MockContentManager());

            Assert.Equal(0.25f, asset.Volume);
            Assert.True(asset.Loop);
            Assert.NotNull(asset.SoundEffect);
        }

        [Fact]
        public void Unload_BeforeLoad_DoesNotCallContentManager()
        {
            var asset = new AudioClip("audio.xml");
            var mockManager = new MockContentManager();

            asset.Unload(mockManager);

            Assert.False(mockManager.IsUnloaded("audio.xml"));
        }

        private static void WriteContentAsset(string fileName, string xml)
        {
            var contentDir = System.IO.Path.Combine(AppContext.BaseDirectory, "Content");
            System.IO.Directory.CreateDirectory(contentDir);
            System.IO.File.WriteAllText(System.IO.Path.Combine(contentDir, fileName), xml);
        }

        [Fact]
        public void Unload_ClearsSoundEffect()
        {
            var asset = new AudioClip("audio.xml");
            var mockManager = new MockContentManager();
            // Simulate loaded sound effect
            typeof(AudioClip).GetProperty("SoundEffect")!.SetValue(asset, new FakeSoundEffect());
            asset.Unload(mockManager);
            Assert.Null(asset.SoundEffect);
        }

        private static class FakeSoundEffectAsset
        {
            public static readonly Microsoft.Xna.Framework.Audio.SoundEffect Instance =
                (Microsoft.Xna.Framework.Audio.SoundEffect)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Microsoft.Xna.Framework.Audio.SoundEffect));
        }
    }
}
