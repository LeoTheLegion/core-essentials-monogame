using Microsoft.Xna.Framework;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// One pooled particle instance. The owning <see cref="ParticleSystemComponent"/> keeps a
/// fixed-size array of these and swaps dead ones to the end, so bursts never allocate.
/// Position and velocity are in world (game) units.
/// </summary>
public struct Particle
{
    /// <summary>Current world position.</summary>
    public Vector2 Position;

    /// <summary>Current velocity in game units per second.</summary>
    public Vector2 Velocity;

    /// <summary>Age in seconds since emission.</summary>
    public float Age;

    /// <summary>Total lifetime in seconds; dead once <see cref="Age"/> reaches this.</summary>
    public float Lifetime;

    /// <summary>Drawn rotation in radians.</summary>
    public float Rotation;

    /// <summary>Rotation rate in radians per second.</summary>
    public float Spin;

    /// <summary>Normalized life in [0, 1].</summary>
    public float NormalizedLife => Lifetime <= 0f ? 1f : MathHelper.Clamp(Age / Lifetime, 0f, 1f);

    /// <summary>Whether this particle is still alive.</summary>
    public bool IsAlive => Age < Lifetime;
}
