using System;
using System.Collections.Generic;
using System.Linq;

namespace CoreEssentials.Assets;

/// <summary>
/// One property curve in an <see cref="AnimationClip"/>, bound to a descendant by
/// <see cref="Path"/> (<c>""</c> is the animated entity itself) and to a single
/// float property by <see cref="Property"/>.
/// </summary>
public class AnimationTrack
{
    /// <summary>The property names a track may bind to.</summary>
    public static IReadOnlyList<string> SupportedProperties { get; } = new[]
    {
        "localPosition.x",
        "localPosition.y",
        "localRotation",
        "localScale.x",
        "localScale.y",
    };

    /// <summary>Gets the relative path of the bound entity (<c>""</c> is the owner itself).</summary>
    public string Path { get; }

    /// <summary>Gets the bound property (one of <see cref="SupportedProperties"/>).</summary>
    public string Property { get; }

    /// <summary>Gets the curve driving the bound property.</summary>
    public AnimationCurve Curve { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimationTrack"/> class.
    /// </summary>
    /// <param name="path">The relative path of the bound entity; <c>""</c> is the owner itself.</param>
    /// <param name="property">The bound property; must be one of <see cref="SupportedProperties"/>.</param>
    /// <param name="curve">The curve driving the property.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="path"/>, <paramref name="property"/> or <paramref name="curve"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="property"/> is empty or not a supported property.</exception>
    public AnimationTrack(string path, string property, AnimationCurve curve)
    {
        Path = path ?? throw new ArgumentNullException(nameof(path));
        if (string.IsNullOrWhiteSpace(property))
            throw new ArgumentException("Track property cannot be null or empty.", nameof(property));
        if (!SupportedProperties.Contains(property))
            throw new ArgumentException(
                $"Unknown animation property '{property}'. Supported properties: {string.Join(", ", SupportedProperties)}.",
                nameof(property));
        Property = property;
        Curve = curve ?? throw new ArgumentNullException(nameof(curve));
    }
}

/// <summary>The sampled value of one <see cref="AnimationTrack"/> at one instant.</summary>
public struct TrackSample
{
    /// <summary>Gets or sets the relative path of the bound entity.</summary>
    public string Path { get; set; }

    /// <summary>Gets or sets the bound property.</summary>
    public string Property { get; set; }

    /// <summary>Gets or sets the sampled value.</summary>
    public float Value { get; set; }
}

/// <summary>
/// A Unity-style animation clip: a set of per-property <see cref="AnimationTrack"/>s
/// plus <see cref="AnimationEvent"/>s, sampled purely by time with no entity access.
/// </summary>
public class AnimationClip
{
    private readonly List<AnimationTrack> _tracks = new();
    private readonly List<AnimationEvent> _events = new();
    private float? _explicitLength;

    /// <summary>Gets or sets the name of the clip.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the frame rate in frames per second (default 30; metadata only).</summary>
    public float FrameRate { get; set; } = 30f;

    /// <summary>
    /// Gets or sets the duration of the clip in seconds. When set explicitly, that
    /// value is used; otherwise it falls back to the maximum key time across all tracks.
    /// </summary>
    public float Length
    {
        get => _explicitLength ?? (_tracks.Count == 0 ? 0f : _tracks.Max(t => t.Curve.Keys.Count == 0 ? 0f : t.Curve.Keys[^1].Time));
        set => _explicitLength = value;
    }

    /// <summary>Gets or sets the wrap mode applied to every track when sampling.</summary>
    public WrapMode WrapMode { get; set; } = WrapMode.Once;

    /// <summary>Gets the tracks of this clip, in insertion order.</summary>
    public IReadOnlyList<AnimationTrack> Tracks => _tracks;

    /// <summary>Gets the events of this clip, sorted by time.</summary>
    public IReadOnlyList<AnimationEvent> Events => _events;

    /// <summary>Initializes a new instance of the <see cref="AnimationClip"/> class.</summary>
    public AnimationClip()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimationClip"/> class.
    /// </summary>
    /// <param name="name">The name of the clip.</param>
    /// <param name="frameRate">The frame rate in frames per second.</param>
    /// <param name="length">The explicit duration, or null to fall back to the maximum key time.</param>
    /// <param name="wrapMode">The wrap mode applied to every track when sampling.</param>
    /// <param name="tracks">The tracks of the clip.</param>
    /// <param name="events">The events of the clip, sorted by time on construction.</param>
    public AnimationClip(
        string name = "",
        float frameRate = 30f,
        float? length = null,
        WrapMode wrapMode = WrapMode.Once,
        IEnumerable<AnimationTrack>? tracks = null,
        IEnumerable<AnimationEvent>? events = null)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        FrameRate = frameRate;
        _explicitLength = length;
        WrapMode = wrapMode;
        if (tracks != null)
        {
            foreach (var track in tracks)
                AddTrack(track);
        }
        if (events != null)
        {
            foreach (var animationEvent in events)
                AddEvent(animationEvent);
        }
    }

    /// <summary>Adds a track to the clip.</summary>
    /// <param name="track">The track to add.</param>
    public void AddTrack(AnimationTrack track)
    {
        if (track == null)
            throw new ArgumentNullException(nameof(track));
        _tracks.Add(track);
    }

    /// <summary>Adds an event to the clip, keeping <see cref="Events"/> sorted by time.</summary>
    /// <param name="animationEvent">The event to add.</param>
    public void AddEvent(AnimationEvent animationEvent)
    {
        if (animationEvent == null)
            throw new ArgumentNullException(nameof(animationEvent));
        int index = _events.FindIndex(e => e.Time > animationEvent.Time);
        if (index < 0)
            _events.Add(animationEvent);
        else
            _events.Insert(index, animationEvent);
    }

    /// <summary>
    /// Samples every track at <paramref name="time"/> under this clip's
    /// <see cref="WrapMode"/>. Pure: holds no playback state and touches no entities.
    /// </summary>
    /// <param name="time">The time to sample, in seconds from the start of the clip.</param>
    public IReadOnlyList<TrackSample> Sample(float time)
    {
        var samples = new List<TrackSample>(_tracks.Count);
        foreach (var track in _tracks)
        {
            samples.Add(new TrackSample
            {
                Path = track.Path,
                Property = track.Property,
                Value = track.Curve.Evaluate(time, WrapMode, WrapMode),
            });
        }
        return samples;
    }
}
