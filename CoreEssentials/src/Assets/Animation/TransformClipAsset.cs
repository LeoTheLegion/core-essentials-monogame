using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using CoreEssentials.Utils;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Assets;

/// <summary>
/// An XML asset holding a single <see cref="TransformClip"/>: a list of keyframes with
/// position, rotation and scale values over time. Loaded through the
/// <see cref="AssetManager"/> like other XML assets, e.g. "Animations/pop_in.xml".
/// </summary>
public class TransformClipAsset : Asset
{
    private const string XmlNamespace = "https://schemas.coreessentials.monogame/2025/transformclip";
    private const string LegacyXmlNamespace = "http://schemas.coreessentials.monogame/2025/transformclip";

    private TransformClip? _clip;

    /// <summary>Gets the loaded clip, or null before <see cref="Load"/> runs.</summary>
    public TransformClip? Clip => _clip;

    /// <summary>
    /// Initializes a new instance of the <see cref="TransformClipAsset"/> class.
    /// </summary>
    /// <param name="name">The name of the XML asset to load.</param>
    public TransformClipAsset(string name) : base(name)
    {
    }

    /// <summary>
    /// Loads the clip from its XML file. The file must use the
    /// <c>TransformClipData</c> root element.
    /// </summary>
    /// <param name="contentManager">The content manager used to read the XML file.</param>
    public override void Load(IContentManager contentManager)
    {
        if (contentManager == null)
            throw new ArgumentNullException(nameof(contentManager));

        if (!Path.GetExtension(Name).Equals(".xml", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Unsupported transform clip format: {Path.GetExtension(Name)}. Use .xml format");

        var xml = AssetManager.LoadAsset<XMLAsset>(Name);
        if (xml == null)
            throw new ArgumentNullException(nameof(Name), "XML data cannot be null.");
        if (xml.XMLContent == null)
            throw new InvalidOperationException("XML content is missing.");

        TransformClipDataXml? data;
        try
        {
            data = SafeXml.DeserializeWithNamespaces(typeof(TransformClipDataXml), xml.XMLContent,
                XmlNamespace, LegacyXmlNamespace) as TransformClipDataXml
                ?? throw new InvalidOperationException("Failed to deserialize transform clip metadata.");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to deserialize XML transform clip metadata: {ex.Message}", ex);
        }

        var keyframes = new List<Keyframe>();
        if (data.Keyframes != null)
        {
            foreach (var k in data.Keyframes)
            {
                keyframes.Add(new Keyframe(
                    k.Time,
                    k.Position != null ? new Vector2(k.Position.X, k.Position.Y) : null,
                    k.Rotation,
                    k.Scale != null ? new Vector2(k.Scale.X, k.Scale.Y) : null));
            }
        }

        _clip = new TransformClip(keyframes);
    }

    /// <summary>Unloads the clip. No GPU resources are held.</summary>
    /// <param name="contentManager">Unused.</param>
    public override void Unload(IContentManager contentManager) => _clip = null;

    /// <summary>
    /// XML serializable class for a transform clip. Each <c>Keyframe</c> may omit any
    /// channel; omitted channels are not animated by that keyframe.
    /// </summary>
    [XmlRoot("TransformClipData", Namespace = XmlNamespace)]
    public class TransformClipDataXml
    {
        /// <summary>The keyframes of the clip, in any order (sorted by time on load).</summary>
        [XmlElement("Keyframe")]
        public List<KeyframeXml>? Keyframes { get; set; }

        /// <summary>XML serializable class for one keyframe.</summary>
        public class KeyframeXml
        {
            /// <summary>The time of the keyframe in seconds from the start of the clip.</summary>
            public float Time { get; set; }

            /// <summary>The position at this keyframe, or null to leave position untouched.</summary>
            [XmlElement(IsNullable = true)]
            public Vector2Xml? Position { get; set; }

            /// <summary>The rotation at this keyframe in radians, or null to leave rotation untouched.</summary>
            [XmlElement(IsNullable = true)]
            public float? Rotation { get; set; }

            /// <summary>The scale at this keyframe, or null to leave scale untouched.</summary>
            [XmlElement(IsNullable = true)]
            public Vector2Xml? Scale { get; set; }
        }

        /// <summary>XML serializable class for a two-component vector.</summary>
        public class Vector2Xml
        {
            /// <summary>Gets or sets the X component.</summary>
            public float X { get; set; }

            /// <summary>Gets or sets the Y component.</summary>
            public float Y { get; set; }
        }
    }
}
