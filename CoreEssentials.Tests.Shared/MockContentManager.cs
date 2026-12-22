using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CoreEssentials.Assets;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Tests
{
    public class MockContentManager : IContentManager
    {
        private readonly Dictionary<string, object> _assets = new();
        private readonly HashSet<string> _loadedAssets = new();
        private readonly HashSet<string> _unloadedAssets = new();

        private readonly Dictionary<Type, Func<object, object>> _typeConverters = new()
        {
            { typeof(Texture2D), (obj) => obj ?? MockTexture.Instance },
            { typeof(SoundEffect), (obj) => obj ?? MockSoundEffect.Instance },
            { typeof(Effect), (obj) => obj ?? FakeEffect.Instance }
        };

        public void AddAsset<T>(string name, T asset) => _assets[name] = asset!;

        public T Load<T>(string assetName)
        {
            _loadedAssets.Add(assetName);
            if (_assets.TryGetValue(assetName, out var asset))
            {
                if (_typeConverters.TryGetValue(typeof(T), out var converter))
                {
                    return (T)converter(asset);
                }

                return (T)asset;
            }

            if (_typeConverters.TryGetValue(typeof(T), out var defaultConverter))
            {
                return (T)defaultConverter(null!);
            }

            throw new InvalidOperationException($"Asset not found: {assetName}");
        }

        public void Unload(string assetName)
        {
            _assets.Remove(assetName);
            _loadedAssets.Remove(assetName);
            _unloadedAssets.Add(assetName);
        }

        public bool IsLoaded(string assetName) => _loadedAssets.Contains(assetName);
        public bool IsUnloaded(string assetName) => _unloadedAssets.Contains(assetName);
    }

    public static class MockTexture
    {
        public static Texture2D Instance { get; } = CreateMockTexture();

        private static Texture2D CreateMockTexture()
        {
            return null!;
        }
    }

    public static class MockSoundEffect
    {
        public static SoundEffect Instance { get; } = CreateMockSoundEffect();

        private static SoundEffect CreateMockSoundEffect()
        {
            return null!;
        }
    }

    public static class FakeEffect
    {
        public static readonly Effect Instance = (Effect)RuntimeHelpers.GetUninitializedObject(typeof(Effect));
    }
}
