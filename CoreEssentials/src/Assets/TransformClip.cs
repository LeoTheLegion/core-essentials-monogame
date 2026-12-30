using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace CoreEssentials.Assets;

/// <summary>
/// A Unity-style keyframe animation clip that drives an entity's position, rotation and
/// scale over time. Keyframes are sorted by time; between two keyframes each channel is
/// linearly interpolated. A channel with no keyframes is never written. This is pure
/// sampling math — playback state lives in <see cref="TransformClipPlayer"/>.
/// </summary>
public class TransformClip
{
    private readonly List<Keyframe> _keyframes;

    /// <summary>Gets the keyframes of this clip, sorted by time.</summary>
    public IReadOnlyList<Keyframe> Keyframes => _keyframes;

    /// <summary>Gets the duration of the clip in seconds (the time of the last keyframe).</summary>
    public float Duration => _keyframes.Count == 0 ? 0f : _keyframes[^1].Time;

    /// <summary>Gets whether the clip has at least one keyframe.</summary>
    public bool HasKeyframes => _keyframes.Count > 0;

    /// <summary>
    /// Initializes a new instance of the <see cref="TransformClip"/> class.
    /// </summary>
    /// <param name="keyframes">The keyframes of the clip; they are sorted by time.</param>
    public TransformClip(IEnumerable<Keyframe> keyframes)
    {
        if (keyframes == null)
            throw new ArgumentNullException(nameof(keyframes));

        _keyframes = keyframes.OrderBy(k => k.Time).ToList();
    }

    /// <summary>
    /// Samples the clip at <paramref name="time"/> seconds. Returns only the channels
    /// that have keyframes; a channel holds its first keyframe's value before the first
    /// keyframe and its last keyframe's value after the last one.
    /// </summary>
    /// <param name="time">The time to sample, in seconds from the start of the clip.</param>
    public TransformSample Sample(float time)
    {
        var sample = new TransformSample();
        if (_keyframes.Count == 0)
            return sample;

        float clamped = Math.Max(0f, time);
        if (clamped >= Duration)
        {
            ApplyLast(ref sample);
            return sample;
        }

        int next = _keyframes.FindIndex(k => k.Time > clamped);
        if (next < 0)
        {
            ApplyLast(ref sample);
            return sample;
        }

        if (next == 0)
        {
            ApplyFirst(ref sample);
            return sample;
        }

        var from = _keyframes[next - 1];
        var to = _keyframes[next];
        float span = to.Time - from.Time;
        float t = span > 0f ? (clamped - from.Time) / span : 0f;
        Interpolate(ref sample, from, to, t);
        return sample;
    }

    private void ApplyFirst(ref TransformSample sample)
    {
        var first = _keyframes[0];
        sample.Position = first.Position;
        sample.Rotation = first.Rotation;
        sample.Scale = first.Scale;
    }

    private void ApplyLast(ref TransformSample sample)
    {
        var last = _keyframes[^1];
        sample.Position = last.Position;
        sample.Rotation = last.Rotation;
        sample.Scale = last.Scale;
    }

    private static void Interpolate(ref TransformSample sample, Keyframe from, Keyframe to, float t)
    {
        if (from.Position.HasValue && to.Position.HasValue)
            sample.Position = Vector2.Lerp(from.Position.Value, to.Position.Value, t);
        else
            sample.Position = from.Position ?? to.Position;

        if (from.Rotation.HasValue && to.Rotation.HasValue)
            sample.Rotation = MathHelper.Lerp(from.Rotation.Value, to.Rotation.Value, t);
        else
            sample.Rotation = from.Rotation ?? to.Rotation;

        if (from.Scale.HasValue && to.Scale.HasValue)
            sample.Scale = Vector2.Lerp(from.Scale.Value, to.Scale.Value, t);
        else
            sample.Scale = from.Scale ?? to.Scale;
    }
}

/// <summary>
/// The result of sampling a <see cref="TransformClip"/>: the transform values at one
/// instant. A null channel means the clip does not animate that channel.
/// </summary>
public struct TransformSample
{
    /// <summary>Gets or sets the sampled position, or null when the clip has no position keyframes.</summary>
    public Vector2? Position { get; set; }

    /// <summary>Gets or sets the sampled rotation in radians, or null when the clip has no rotation keyframes.</summary>
    public float? Rotation { get; set; }

    /// <summary>Gets or sets the sampled scale, or null when the clip has no scale keyframes.</summary>
    public Vector2? Scale { get; set; }
}
