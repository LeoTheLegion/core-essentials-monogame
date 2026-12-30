namespace CoreEssentials.Assets;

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
