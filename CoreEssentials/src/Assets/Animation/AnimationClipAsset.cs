using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using CoreEssentials.Utils;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Assets;

/// <summary>
/// An XML asset holding a single <see cref="AnimationClip"/>: per-property tracks of
/// keyframes plus events over time. Loaded through the <see cref="AssetManager"/> like
/// other XML assets, e.g. "Animations/arm_recoil.xml".
/// </summary>
public class AnimationClipAsset : Asset
{
    private const string XmlNamespace = "https://schemas.coreessentials.monogame/2025/animationclip";
    private const string LegacyXmlNamespace = "http://schemas.coreessentials.monogame/2025/animationclip";

    private AnimationClip? _clip;

    /// <summary>Gets the loaded clip, or null before <see cref="Load"/> runs.</summary>
    public AnimationClip? Clip => _clip;

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimationClipAsset"/> class.
    /// </summary>
    /// <param name="name">The name of the XML asset to load.</param>
    public AnimationClipAsset(string name) : base(name)
    {
    }

    /// <summary>
    /// Loads the clip from its XML file. The file must use the
    /// <c>AnimationClipData</c> root element.
    /// </summary>
    /// <param name="contentManager">The content manager used to read the XML file.</param>
    public override void Load(IContentManager contentManager)
    {
        if (contentManager == null)
            throw new ArgumentNullException(nameof(contentManager));

        if (!Path.GetExtension(Name).Equals(".xml", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Unsupported animation clip format: {Path.GetExtension(Name)}. Use .xml format");

        var xml = AssetManager.LoadAsset<XMLAsset>(Name);
        if (xml == null)
            throw new ArgumentNullException(nameof(Name), "XML data cannot be null.");
        if (xml.XMLContent == null)
            throw new InvalidOperationException("XML content is missing.");

        AnimationClipDataXml? data;
        try
        {
            data = SafeXml.DeserializeWithNamespaces(typeof(AnimationClipDataXml), xml.XMLContent,
                XmlNamespace, LegacyXmlNamespace) as AnimationClipDataXml
                ?? throw new InvalidOperationException("Failed to deserialize animation clip metadata.");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to deserialize XML animation clip metadata: {ex.Message}", ex);
        }

        var clip = new AnimationClip(
            data.Name ?? string.Empty,
            data.FrameRate ?? 30f,
            data.Length,
            ParseWrapMode(data.WrapMode));

        if (data.Tracks != null)
        {
            foreach (var trackXml in data.Tracks)
            {
                var curve = new AnimationCurve();
                if (trackXml.Keys != null)
                {
                    foreach (var keyXml in trackXml.Keys)
                    {
                        curve.AddKey(new CurveKeyframe(
                            keyXml.Time,
                            keyXml.Value,
                            keyXml.InTangent ?? 0f,
                            keyXml.OutTangent ?? 0f,
                            ParseTangentMode(keyXml.InTangentMode),
                            ParseTangentMode(keyXml.OutTangentMode)));
                    }
                }
                clip.AddTrack(new AnimationTrack(trackXml.Path ?? string.Empty, trackXml.Property ?? string.Empty, curve));
            }
        }

        if (data.Events != null)
        {
            foreach (var eventXml in data.Events)
            {
                var animationEvent = new AnimationEvent
                {
                    Time = eventXml.Time,
                    FunctionName = eventXml.FunctionName ?? string.Empty,
                    FloatParameter = eventXml.FloatParameter ?? 0f,
                    HasFloatParameter = eventXml.FloatParameter.HasValue,
                    IntParameter = eventXml.IntParameter ?? 0,
                    HasIntParameter = eventXml.IntParameter.HasValue,
                    StringParameter = eventXml.StringParameter ?? string.Empty,
                    HasStringParameter = eventXml.StringParameter != null,
                };
                clip.AddEvent(animationEvent);
            }
        }

        _clip = clip;
    }

    /// <summary>Unloads the clip. No GPU resources are held.</summary>
    /// <param name="contentManager">Unused.</param>
    public override void Unload(IContentManager contentManager) => _clip = null;

    private static WrapMode ParseWrapMode(string? wrapMode)
    {
        if (string.IsNullOrWhiteSpace(wrapMode))
            return WrapMode.Once;
        if (Enum.TryParse(wrapMode, ignoreCase: true, out WrapMode parsed))
            return parsed;
        throw new InvalidOperationException($"Unknown wrap mode '{wrapMode}' (expected 'Once', 'Loop', 'PingPong' or 'ClampForever').");
    }

    private static TangentMode ParseTangentMode(string? tangentMode)
    {
        if (string.IsNullOrWhiteSpace(tangentMode))
            return TangentMode.Linear;
        if (Enum.TryParse(tangentMode, ignoreCase: true, out TangentMode parsed))
            return parsed;
        throw new InvalidOperationException($"Unknown tangent mode '{tangentMode}' (expected 'Linear', 'Constant' or 'Smooth').");
    }

    /// <summary>
    /// XML serializable class for an animation clip. <c>FrameRate</c> defaults to 30
    /// and <c>Length</c> falls back to the maximum key time when omitted.
    /// </summary>
    [XmlRoot("AnimationClipData", Namespace = XmlNamespace)]
    public class AnimationClipDataXml
    {
        /// <summary>The name of the clip.</summary>
        [XmlElement(IsNullable = true)]
        public string? Name { get; set; }

        /// <summary>The frame rate in frames per second (default 30).</summary>
        [XmlElement(IsNullable = true)]
        public float? FrameRate { get; set; }

        /// <summary>The explicit duration in seconds, or null to fall back to the maximum key time.</summary>
        [XmlElement(IsNullable = true)]
        public float? Length { get; set; }

        /// <summary>The wrap mode name: "Once", "Loop", "PingPong" or "ClampForever" (default "Once").</summary>
        [XmlElement(IsNullable = true)]
        public string? WrapMode { get; set; }

        /// <summary>The tracks of the clip.</summary>
        [XmlElement("Track")]
        public List<TrackXml>? Tracks { get; set; }

        /// <summary>The events of the clip.</summary>
        [XmlElement("Event")]
        public List<EventXml>? Events { get; set; }

        /// <summary>XML serializable class for one track.</summary>
        public class TrackXml
        {
            /// <summary>The relative path of the bound entity (empty for the owner itself).</summary>
            [XmlElement(IsNullable = true)]
            public string? Path { get; set; }

            /// <summary>The bound property, e.g. "localPosition.x".</summary>
            [XmlElement(IsNullable = true)]
            public string? Property { get; set; }

            /// <summary>The keyframes of the track's curve.</summary>
            [XmlElement("Key")]
            public List<KeyXml>? Keys { get; set; }
        }

        /// <summary>XML serializable class for one curve keyframe.</summary>
        public class KeyXml
        {
            /// <summary>The time of the keyframe in seconds.</summary>
            public float Time { get; set; }

            /// <summary>The value at this keyframe.</summary>
            public float Value { get; set; }

            /// <summary>The tangent entering this keyframe (default 0).</summary>
            [XmlElement(IsNullable = true)]
            public float? InTangent { get; set; }

            /// <summary>The tangent leaving this keyframe (default 0).</summary>
            [XmlElement(IsNullable = true)]
            public float? OutTangent { get; set; }

            /// <summary>The incoming tangent mode name (default "Linear").</summary>
            [XmlElement(IsNullable = true)]
            public string? InTangentMode { get; set; }

            /// <summary>The outgoing tangent mode name (default "Linear").</summary>
            [XmlElement(IsNullable = true)]
            public string? OutTangentMode { get; set; }
        }

        /// <summary>XML serializable class for one event.</summary>
        public class EventXml
        {
            /// <summary>The time of the event in seconds.</summary>
            public float Time { get; set; }

            /// <summary>The name of the event.</summary>
            [XmlElement(IsNullable = true)]
            public string? FunctionName { get; set; }

            /// <summary>The float parameter, or null when unset.</summary>
            [XmlElement(IsNullable = true)]
            public float? FloatParameter { get; set; }

            /// <summary>The int parameter, or null when unset.</summary>
            [XmlElement(IsNullable = true)]
            public int? IntParameter { get; set; }

            /// <summary>The string parameter, or null when unset.</summary>
            [XmlElement(IsNullable = true)]
            public string? StringParameter { get; set; }
        }
    }
}
