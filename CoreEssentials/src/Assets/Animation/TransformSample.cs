using Microsoft.Xna.Framework;

namespace CoreEssentials.Assets;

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
