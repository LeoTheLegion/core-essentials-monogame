using System;
using System.Collections.Generic;
using System.Linq;

namespace CoreEssentials.Assets;

/// <summary>How a <see cref="AnimationCurve"/> behaves outside its keyed range.</summary>
public enum WrapMode
{
    /// <summary>Clamp to the first or last key value outside the keyed range.</summary>
    Once,

    /// <summary>Repeat the keyed range from its start when time passes the last key.</summary>
    Loop,

    /// <summary>Play the keyed range forward, then backward, repeating.</summary>
    PingPong,

    /// <summary>Clamp to the first or last key value outside the keyed range, forever.</summary>
    ClampForever,
}

/// <summary>How the tangents of a <see cref="CurveKeyframe"/> shape the curve.</summary>
public enum TangentMode
{
    /// <summary>Hermite segment using the keyframe's tangent values.</summary>
    Linear,

    /// <summary>Hold the keyframe's value until the next keyframe (step).</summary>
    Constant,

    /// <summary>Hermite segment using equalized in/out tangents.</summary>
    Smooth,
}

/// <summary>
/// A single keyframe in an <see cref="AnimationCurve"/>: a value at a time, with
/// in/out tangents that shape the curve entering and leaving the keyframe.
/// </summary>
public class CurveKeyframe
{
    /// <summary>Gets or sets the time of this keyframe, in seconds.</summary>
    public float Time { get; set; }

    /// <summary>Gets or sets the value at this keyframe.</summary>
    public float Value { get; set; }

    /// <summary>Gets or sets the tangent entering this keyframe (derivative per second).</summary>
    public float InTangent { get; set; }

    /// <summary>Gets or sets the tangent leaving this keyframe (derivative per second).</summary>
    public float OutTangent { get; set; }

    /// <summary>Gets or sets how the incoming segment is shaped at this keyframe.</summary>
    public TangentMode InTangentMode { get; set; }

    /// <summary>Gets or sets how the outgoing segment is shaped from this keyframe.</summary>
    public TangentMode OutTangentMode { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="CurveKeyframe"/> class.
    /// </summary>
    /// <param name="time">The time of this keyframe, in seconds.</param>
    /// <param name="value">The value at this keyframe.</param>
    /// <param name="inTangent">The tangent entering this keyframe.</param>
    /// <param name="outTangent">The tangent leaving this keyframe.</param>
    /// <param name="inTangentMode">How the incoming segment is shaped.</param>
    /// <param name="outTangentMode">How the outgoing segment is shaped.</param>
    public CurveKeyframe(
        float time,
        float value,
        float inTangent = 0f,
        float outTangent = 0f,
        TangentMode inTangentMode = TangentMode.Linear,
        TangentMode outTangentMode = TangentMode.Linear)
    {
        Time = time;
        Value = value;
        InTangent = inTangent;
        OutTangent = outTangent;
        InTangentMode = inTangentMode;
        OutTangentMode = outTangentMode;
    }
}

/// <summary>
/// A one-dimensional keyframe curve, Unity-style: sorted keyframes evaluated with
/// cubic Hermite interpolation between them. Pure math with no playback state.
/// </summary>
public class AnimationCurve
{
    private readonly List<CurveKeyframe> _keys = new();

    /// <summary>Gets the keyframes of this curve, sorted by time.</summary>
    public IReadOnlyList<CurveKeyframe> Keys => _keys;

    /// <summary>
    /// Gets the span of the keyed range in seconds (last key time minus first key time),
    /// or 0 when the curve has fewer than two keys.
    /// </summary>
    public float Length => _keys.Count < 2 ? 0f : _keys[^1].Time - _keys[0].Time;

    /// <summary>Gets or sets how sampling behaves before the first keyframe.</summary>
    public WrapMode PreWrapMode { get; set; } = WrapMode.ClampForever;

    /// <summary>Gets or sets how sampling behaves after the last keyframe.</summary>
    public WrapMode PostWrapMode { get; set; } = WrapMode.ClampForever;

    /// <summary>Evaluates the curve at <paramref name="time"/> using <see cref="PreWrapMode"/> and <see cref="PostWrapMode"/>.</summary>
    /// <param name="time">The time to evaluate, in seconds.</param>
    public float Evaluate(float time) => Evaluate(time, PreWrapMode, PostWrapMode);

    /// <summary>
    /// Evaluates the curve at <paramref name="time"/> using the given wrap modes for
    /// out-of-range times. With fewer than two keys the curve is constant at the
    /// first key's value, or 0 when empty.
    /// </summary>
    /// <param name="time">The time to evaluate, in seconds.</param>
    /// <param name="preWrapMode">Wrap mode applied before the first keyframe.</param>
    /// <param name="postWrapMode">Wrap mode applied after the last keyframe.</param>
    public float Evaluate(float time, WrapMode preWrapMode, WrapMode postWrapMode)
    {
        if (_keys.Count == 0)
            return 0f;
        if (_keys.Count == 1)
            return _keys[0].Value;

        float first = _keys[0].Time;
        float last = _keys[^1].Time;
        if (time < first)
            time = WrapTime(time, first, last, preWrapMode);
        else if (time > last)
            time = WrapTime(time, first, last, postWrapMode);

        if (time <= first)
            return _keys[0].Value;
        if (time >= last)
            return _keys[^1].Value;

        int next = _keys.FindIndex(k => k.Time > time);
        var from = _keys[next - 1];
        var to = _keys[next];
        float span = to.Time - from.Time;
        if (span <= 0f)
            return from.Value;

        float u = (time - from.Time) / span;
        switch (from.OutTangentMode)
        {
            case TangentMode.Constant:
                return from.Value;
            case TangentMode.Linear:
            {
                float delta = to.Value - from.Value;
                return Hermite(u, from.Value, delta, to.Value, delta);
            }
            default:
                return Hermite(u, from.Value, from.OutTangent * span, to.Value, to.InTangent * span);
        }
    }

    private static float Hermite(float u, float fromValue, float fromTangent, float toValue, float toTangent)
    {
        float u2 = u * u;
        float u3 = u2 * u;
        float h00 = 2f * u3 - 3f * u2 + 1f;
        float h10 = u3 - 2f * u2 + u;
        float h01 = -2f * u3 + 3f * u2;
        float h11 = u3 - u2;
        return h00 * fromValue + h10 * fromTangent + h01 * toValue + h11 * toTangent;
    }

    private static float WrapTime(float time, float first, float last, WrapMode mode)
    {
        float span = last - first;
        if (span <= 0f)
            return first;

        switch (mode)
        {
            case WrapMode.Loop:
                return first + PositiveMod(time - first, span);
            case WrapMode.PingPong:
            {
                float cycle = 2f * span;
                float offset = PositiveMod(time - first, cycle);
                return offset <= span ? first + offset : first + cycle - offset;
            }
            default:
                return Math.Clamp(time, first, last);
        }
    }

    private static float PositiveMod(float value, float modulus) => ((value % modulus) + modulus) % modulus;

    /// <summary>Adds a keyframe, keeping <see cref="Keys"/> sorted by time and replacing any key at the same time.</summary>
    /// <param name="key">The keyframe to add.</param>
    public void AddKey(CurveKeyframe key)
    {
        if (key == null)
            throw new ArgumentNullException(nameof(key));

        for (int i = 0; i < _keys.Count; i++)
        {
            if (_keys[i].Time == key.Time)
            {
                _keys[i] = key;
                return;
            }
            if (_keys[i].Time > key.Time)
            {
                _keys.Insert(i, key);
                return;
            }
        }
        _keys.Add(key);
    }

    /// <summary>Adds a keyframe with the given time and value, keeping <see cref="Keys"/> sorted and replacing any key at the same time.</summary>
    /// <param name="time">The time of the keyframe.</param>
    /// <param name="value">The value of the keyframe.</param>
    /// <param name="inTangent">The tangent entering the keyframe.</param>
    /// <param name="outTangent">The tangent leaving the keyframe.</param>
    /// <param name="inTangentMode">How the incoming segment is shaped.</param>
    /// <param name="outTangentMode">How the outgoing segment is shaped.</param>
    public void AddKey(
        float time,
        float value,
        float inTangent = 0f,
        float outTangent = 0f,
        TangentMode inTangentMode = TangentMode.Linear,
        TangentMode outTangentMode = TangentMode.Linear)
        => AddKey(new CurveKeyframe(time, value, inTangent, outTangent, inTangentMode, outTangentMode));

    /// <summary>Moves the keyframe at <paramref name="index"/> to a new time and value, then re-sorts by time.</summary>
    /// <param name="index">The index of the keyframe to move.</param>
    /// <param name="time">The new time of the keyframe.</param>
    /// <param name="value">The new value of the keyframe.</param>
    public void MoveKey(int index, float time, float value)
    {
        if (index < 0 || index >= _keys.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        _keys[index].Time = time;
        _keys[index].Value = value;
        _keys.Sort((a, b) => a.Time.CompareTo(b.Time));
    }

    /// <summary>Removes the keyframe at <paramref name="index"/>.</summary>
    /// <param name="index">The index of the keyframe to remove.</param>
    public void RemoveKey(int index)
    {
        if (index < 0 || index >= _keys.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        _keys.RemoveAt(index);
    }

    /// <summary>Removes all keyframes.</summary>
    public void ClearKeys() => _keys.Clear();

    /// <summary>Replaces all keys with copies of the given keyframes, sorted by time.</summary>
    /// <param name="keys">The keyframes to use.</param>
    public void SetKeys(IEnumerable<CurveKeyframe> keys)
    {
        if (keys == null)
            throw new ArgumentNullException(nameof(keys));
        _keys.Clear();
        _keys.AddRange(keys.OrderBy(k => k.Time).Select(CloneKey));
    }

    /// <summary>Copies all keys and wrap modes from another curve, replacing the current contents.</summary>
    /// <param name="other">The curve to copy from.</param>
    public void CopyFrom(AnimationCurve other)
    {
        if (other == null)
            throw new ArgumentNullException(nameof(other));
        SetKeys(other._keys);
        PreWrapMode = other.PreWrapMode;
        PostWrapMode = other.PostWrapMode;
    }

    /// <summary>
    /// Equalizes the in/out tangents of the keyframe at <paramref name="index"/> to the
    /// average of its neighboring segment slopes and marks both tangent modes Smooth.
    /// </summary>
    /// <param name="index">The index of the keyframe to smooth.</param>
    public void SmoothTangents(int index)
    {
        if (index < 0 || index >= _keys.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        var key = _keys[index];
        float? slopeIn = index > 0 && _keys[index - 1].Time != key.Time
            ? (key.Value - _keys[index - 1].Value) / (key.Time - _keys[index - 1].Time)
            : null;
        float? slopeOut = index < _keys.Count - 1 && _keys[index + 1].Time != key.Time
            ? (_keys[index + 1].Value - key.Value) / (_keys[index + 1].Time - key.Time)
            : null;
        float slope = slopeIn.HasValue && slopeOut.HasValue
            ? (slopeIn.Value + slopeOut.Value) / 2f
            : slopeIn ?? slopeOut ?? 0f;
        key.InTangent = slope;
        key.OutTangent = slope;
        key.InTangentMode = TangentMode.Smooth;
        key.OutTangentMode = TangentMode.Smooth;
    }

    /// <summary>Smooths the tangents of every keyframe.</summary>
    public void SmoothTangents()
    {
        for (int i = 0; i < _keys.Count; i++)
            SmoothTangents(i);
    }

    /// <summary>Creates a straight two-key linear curve from one point to another.</summary>
    /// <param name="startTime">The time of the start key.</param>
    /// <param name="startValue">The value of the start key.</param>
    /// <param name="endTime">The time of the end key.</param>
    /// <param name="endValue">The value of the end key.</param>
    public static AnimationCurve Linear(float startTime, float startValue, float endTime, float endValue)
    {
        float slope = endTime == startTime ? 0f : (endValue - startValue) / (endTime - startTime);
        var curve = new AnimationCurve();
        curve.AddKey(startTime, startValue, slope, slope, TangentMode.Linear, TangentMode.Linear);
        curve.AddKey(endTime, endValue, slope, slope, TangentMode.Linear, TangentMode.Linear);
        return curve;
    }

    /// <summary>Creates a two-key ease-in-out curve that starts and ends flat.</summary>
    /// <param name="startTime">The time of the start key.</param>
    /// <param name="startValue">The value of the start key.</param>
    /// <param name="endTime">The time of the end key.</param>
    /// <param name="endValue">The value of the end key.</param>
    public static AnimationCurve EaseInOut(float startTime, float startValue, float endTime, float endValue)
    {
        var curve = new AnimationCurve();
        curve.AddKey(startTime, startValue, 0f, 0f, TangentMode.Smooth, TangentMode.Smooth);
        curve.AddKey(endTime, endValue, 0f, 0f, TangentMode.Smooth, TangentMode.Smooth);
        return curve;
    }

    /// <summary>Creates a two-key constant curve holding <paramref name="value"/> over the range.</summary>
    /// <param name="startTime">The time of the start key.</param>
    /// <param name="endTime">The time of the end key.</param>
    /// <param name="value">The held value.</param>
    public static AnimationCurve Constant(float startTime, float endTime, float value)
    {
        var curve = new AnimationCurve();
        curve.AddKey(startTime, value, 0f, 0f, TangentMode.Constant, TangentMode.Constant);
        curve.AddKey(endTime, value, 0f, 0f, TangentMode.Constant, TangentMode.Constant);
        return curve;
    }

    private static CurveKeyframe CloneKey(CurveKeyframe key) => new(
        key.Time, key.Value, key.InTangent, key.OutTangent, key.InTangentMode, key.OutTangentMode);
}
