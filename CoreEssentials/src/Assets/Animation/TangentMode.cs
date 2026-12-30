namespace CoreEssentials.Assets;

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
