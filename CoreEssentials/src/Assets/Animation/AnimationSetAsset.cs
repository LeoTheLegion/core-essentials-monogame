using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using CoreEssentials.Utils;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Assets;

/// <summary>
/// An XML asset holding several named animations that share one sprite sheet. Each
/// <c>Animation</c> entry references a <see cref="Sprite"/> asset (its own
/// <c>SpriteData</c> XML with a <c>Frames</c> sequence) and carries playback defaults
/// (looping, speed, flip). Loaded through the <see cref="AssetManager"/>, e.g.
/// "Animations/character.xml", and consumed by <c>AnimationComponent</c> via its
/// <c>AnimationSetAsset</c> property.
/// </summary>
public class AnimationSetAsset : Asset
{
    private const string XmlNamespace = "https://schemas.coreessentials.monogame/2025/animation";
    private const string LegacyXmlNamespace = "http://schemas.coreessentials.monogame/2025/animation";

    private readonly Dictionary<string, AnimationDefinition> _animations = new();

    /// <summary>Gets the animation definitions by name, in declaration order.</summary>
    public IReadOnlyDictionary<string, AnimationDefinition> Animations => _animations;

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimationSetAsset"/> class.
    /// </summary>
    /// <param name="name">The name of the XML asset to load.</param>
    public AnimationSetAsset(string name) : base(name)
    {
    }

    /// <summary>
    /// Loads the animation set from its XML file, resolving each entry's sprite asset.
    /// The file must use the <c>AnimationSetData</c> root element.
    /// </summary>
    /// <param name="contentManager">The content manager used to read the XML file.</param>
    public override void Load(IContentManager contentManager)
    {
        if (contentManager == null)
            throw new ArgumentNullException(nameof(contentManager));

        if (!Path.GetExtension(Name).Equals(".xml", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Unsupported animation set format: {Path.GetExtension(Name)}. Use .xml format");

        var xml = AssetManager.LoadAsset<XMLAsset>(Name);
        if (xml == null)
            throw new ArgumentNullException(nameof(Name), "XML data cannot be null.");
        if (xml.XMLContent == null)
            throw new InvalidOperationException("XML content is missing.");

        AnimationSetDataXml? data;
        try
        {
            data = SafeXml.DeserializeWithNamespaces(typeof(AnimationSetDataXml), xml.XMLContent,
                XmlNamespace, LegacyXmlNamespace) as AnimationSetDataXml
                ?? throw new InvalidOperationException("Failed to deserialize animation set metadata.");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to deserialize XML animation set metadata: {ex.Message}", ex);
        }

        _animations.Clear();
        if (data.Animations != null)
        {
            foreach (var entry in data.Animations)
            {
                if (string.IsNullOrWhiteSpace(entry.Name) || string.IsNullOrWhiteSpace(entry.Sprite))
                    throw new InvalidOperationException("Every animation in an animation set needs a Name and a Sprite asset.");
                if (_animations.ContainsKey(entry.Name))
                    throw new InvalidOperationException($"Duplicate animation name '{entry.Name}' in animation set '{Name}'.");

                _animations[entry.Name] = new AnimationDefinition(
                    entry.Name,
                    AssetManager.LoadAsset<Sprite>(entry.Sprite),
                    entry.Looping ?? true,
                    entry.Speed ?? 1f,
                    ParseFlip(entry.Flip));
            }
        }
    }

    /// <summary>Unloads the animation set. Sprites are reference-counted by the AssetManager.</summary>
    /// <param name="contentManager">Unused.</param>
    public override void Unload(IContentManager contentManager) => _animations.Clear();

    private static SpriteEffects ParseFlip(string? flip)
    {
        if (string.IsNullOrWhiteSpace(flip))
            return SpriteEffects.None;

        var effects = SpriteEffects.None;
        foreach (var part in flip.Split(','))
        {
            switch (part.Trim().ToLowerInvariant())
            {
                case "horizontal":
                case "x":
                    effects |= SpriteEffects.FlipHorizontally;
                    break;
                case "vertical":
                case "y":
                    effects |= SpriteEffects.FlipVertically;
                    break;
                default:
                    throw new InvalidOperationException($"Unknown flip value '{part.Trim()}' (expected 'horizontal', 'vertical', 'x' or 'y').");
            }
        }

        return effects;
    }

    /// <summary>
    /// One named animation in an <see cref="AnimationSetAsset"/>: its sprite and playback defaults.
    /// </summary>
    public class AnimationDefinition
    {
        /// <summary>Gets the name of the animation.</summary>
        public string Name { get; }

        /// <summary>Gets the sprite (frame sequence) backing the animation.</summary>
        public Sprite Sprite { get; }

        /// <summary>Gets whether the animation loops by default.</summary>
        public bool Looping { get; }

        /// <summary>Gets the default playback speed multiplier.</summary>
        public float Speed { get; }

        /// <summary>Gets the flip applied while this animation is current.</summary>
        public SpriteEffects Flip { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="AnimationDefinition"/> class.
        /// </summary>
        public AnimationDefinition(string name, Sprite sprite, bool looping, float speed, SpriteEffects flip)
        {
            Name = name;
            Sprite = sprite;
            Looping = looping;
            Speed = speed;
            Flip = flip;
        }
    }

    /// <summary>
    /// XML serializable class for an animation set. Each <c>Animation</c> entry names a
    /// <c>SpriteData</c> asset; <c>Looping</c>, <c>Speed</c> and <c>Flip</c> are optional
    /// defaults (looping, 1.0, none).
    /// </summary>
    [XmlRoot("AnimationSetData", Namespace = XmlNamespace)]
    public class AnimationSetDataXml
    {
        /// <summary>The animations in the set, in declaration order.</summary>
        [XmlElement("Animation")]
        public List<AnimationXml>? Animations { get; set; }

        /// <summary>XML serializable class for one animation entry.</summary>
        public class AnimationXml
        {
            /// <summary>The name used to register and play the animation.</summary>
            public string? Name { get; set; }

            /// <summary>The asset name of the <c>SpriteData</c> XML backing this animation.</summary>
            public string? Sprite { get; set; }

            /// <summary>Whether the animation loops (default true).</summary>
            [XmlElement(IsNullable = true)]
            public bool? Looping { get; set; }

            /// <summary>The playback speed multiplier (default 1.0).</summary>
            [XmlElement(IsNullable = true)]
            public float? Speed { get; set; }

            /// <summary>Flip applied while this animation is current: "horizontal", "vertical", "x", "y" (comma-separated).</summary>
            [XmlElement(IsNullable = true)]
            public string? Flip { get; set; }
        }
    }
}
