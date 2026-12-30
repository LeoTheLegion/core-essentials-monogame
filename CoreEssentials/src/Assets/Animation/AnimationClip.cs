using System;
using System.Collections.Generic;

namespace CoreEssentials.Assets;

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
