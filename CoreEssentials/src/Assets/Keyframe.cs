using Microsoft.Xna.Framework;

namespace CoreEssentials.Assets;

/// <summary>
/// A single keyframe in a <see cref="TransformClip"/>: the transform values an entity
/// should have at <see cref="Time"/> seconds into the clip. Any channel left null is
/// not animated by this keyframe and keeps its previous value.
/// </summary>
public class Keyframe
{
    /// <summary>Gets or sets the time of this keyframe, in seconds from the start of the clip.</summary>
    public float Time { get; set; }

    /// <summary>Gets or sets the position at this keyframe, or null to leave position untouched.</summary>
    public Vector2? Position { get; set; }

    /// <summary>Gets or sets the rotation at this keyframe in radians, or null to leave rotation untouched.</summary>
    public float? Rotation { get; set; }

    /// <summary>Gets or sets the scale at this keyframe, or null to leave scale untouched.</summary>
    public Vector2? Scale { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="Keyframe"/> class.
    /// </summary>
    /// <param name="time">The time of this keyframe, in seconds from the start of the clip.</param>
    /// <param name="position">The position at this keyframe, or null to leave position untouched.</param>
    /// <param name="rotation">The rotation at this keyframe in radians, or null to leave rotation untouched.</param>
    /// <param name="scale">The scale at this keyframe, or null to leave scale untouched.</param>
    public Keyframe(float time, Vector2? position = null, float? rotation = null, Vector2? scale = null)
    {
        Time = time;
        Position = position;
        Rotation = rotation;
        Scale = scale;
    }
}
