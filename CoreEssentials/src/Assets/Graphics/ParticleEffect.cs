using System;
using System.IO;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Serialization;
using CoreEssentials.Utils;
using Microsoft.Xna.Framework;

namespace CoreEssentials.Assets;

/// <summary>
/// Data-driven particle behaviour: emission shape (burst count, speed, spread), motion
/// forces (gravity, drag), and size/color curves over a particle's normalized life.
/// Loaded from XML via the <see cref="AssetManager"/>; consumed by
/// <c>ParticleSystemComponent</c>. All sizes and speeds are game units — the particle
/// texture only supplies the shape, so one texture serves any scale.
/// </summary>
public class ParticleEffect : Asset
{
    private const string MetadataNotLoadedMessage = "Particle effect metadata is not loaded.";
    private const string XmlNamespace = "https://schemas.coreessentials.monogame/2025/particleeffect";
    private const string LegacyXmlNamespace = "http://schemas.coreessentials.monogame/2025/particleeffect";

    private ParticleEffectDataXml? _data;
    private Texture2DAsset? _texture;

    /// <summary>Initializes the particle effect asset.</summary>
    /// <param name="name">The asset name (an XML file under Content).</param>
    public ParticleEffect(string name) : base(name)
    {
    }

    /// <summary>Gets the texture drawn for each particle.</summary>
    public Texture2DAsset? Texture => _texture;

    /// <summary>Gets the maximum number of simultaneously live particles.</summary>
    public int MaxParticles => _data?.MaxParticles ?? 64;

    /// <summary>Gets the number of particles emitted per burst.</summary>
    public int BurstCount => _data?.BurstCount ?? 16;

    /// <summary>Gets the minimum particle lifetime in seconds.</summary>
    public float LifetimeMin => _data?.LifetimeMin ?? 0.3f;

    /// <summary>Gets the maximum particle lifetime in seconds.</summary>
    public float LifetimeMax => _data?.LifetimeMax ?? 0.7f;

    /// <summary>Gets the minimum initial speed in game units per second.</summary>
    public float SpeedMin => _data?.SpeedMin ?? 80f;

    /// <summary>Gets the maximum initial speed in game units per second.</summary>
    public float SpeedMax => _data?.SpeedMax ?? 260f;

    /// <summary>Gets the emission cone in degrees (360 = full circle).</summary>
    public float SpreadDegrees => _data?.SpreadDegrees ?? 360f;

    /// <summary>Gets the initial heading in degrees (0 = +X, positive toward +Y).</summary>
    public float DirectionDegrees => _data?.DirectionDegrees ?? 0f;

    /// <summary>Gets the downward acceleration in game units per second squared.</summary>
    public float Gravity => _data?.Gravity ?? 0f;

    /// <summary>Gets the exponential velocity damping per second.</summary>
    public float Drag => _data?.Drag ?? 0f;

    /// <summary>Samples the size curve (start→end) at a normalized life value in [0, 1].</summary>
    public float SampleSize(float normalizedLife)
    {
        if (_data == null)
            throw new InvalidOperationException(MetadataNotLoadedMessage);
        float t = Math.Clamp(normalizedLife, 0f, 1f);
        return _data.StartSize + (_data.EndSize - _data.StartSize) * t;
    }

    /// <summary>
    /// Samples the color curve at a normalized life value in [0, 1]: start→mid for the
    /// first half, mid→end for the second; a missing mid-color falls back to a single
    /// start→end blend.
    /// </summary>
    public Color SampleColor(float normalizedLife)
    {
        if (_data == null)
            throw new InvalidOperationException(MetadataNotLoadedMessage);
        float t = Math.Clamp(normalizedLife, 0f, 1f);
        var start = ParseColor(_data.StartColor, Color.White);
        var end = ParseColor(_data.EndColor, Color.White);
        if (_data.MidColor == null)
            return Color.Lerp(start, end, t);
        var mid = ParseColor(_data.MidColor, Color.White);
        return t < 0.5f
            ? Color.Lerp(start, mid, t * 2f)
            : Color.Lerp(mid, end, (t - 0.5f) * 2f);
    }

    private static Color ParseColor(string? value, Color fallback)
        => string.IsNullOrWhiteSpace(value) ? fallback : SerializationUtils.ParseColor(value);

    /// <summary>Loads the effect definition and its particle texture.</summary>
    /// <param name="contentManager">The content manager used for loading.</param>
    public override void Load(IContentManager contentManager)
    {
        if (contentManager == null)
            throw new ArgumentNullException(nameof(contentManager));

        if (!Path.GetExtension(Name).Equals(".xml", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Unsupported particle effect format: {Name} — use a .xml file");

        var xml = AssetManager.LoadAsset<XMLAsset>(Name)
            ?? throw new ArgumentNullException(nameof(Name), "Particle effect XML could not be loaded.");

        try
        {
            if (xml.XMLContent == null)
                throw new InvalidOperationException("Particle effect XML content is missing.");

            _data = SafeXml.DeserializeWithNamespaces(typeof(ParticleEffectDataXml), xml.XMLContent,
                XmlNamespace, LegacyXmlNamespace) as ParticleEffectDataXml
                ?? throw new InvalidOperationException("Failed to deserialize particle effect XML.");
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new InvalidOperationException($"Failed to deserialize particle effect metadata: {ex.Message}", ex);
        }

        _texture = string.IsNullOrWhiteSpace(_data.Texture)
            ? null
            : AssetManager.LoadAsset<Texture2DAsset>(_data.Texture);
    }

    /// <summary>Unloads the effect definition and its particle texture.</summary>
    /// <param name="contentManager">The content manager used for unloading.</param>
    public override void Unload(IContentManager contentManager)
    {
        if (_texture != null)
        {
            AssetManager.UnloadAsset<Texture2DAsset>(_texture.Name);
            _texture = null;
        }
        _data = null;
    }

    // Test seams: drive the asset without the AssetManager (mirrors Sprite's Test* pattern).
    internal ParticleEffectDataXml? TestData { get => _data; set => _data = value; }
    internal Texture2DAsset? TestTexture { get => _texture; set => _texture = value; }
}
