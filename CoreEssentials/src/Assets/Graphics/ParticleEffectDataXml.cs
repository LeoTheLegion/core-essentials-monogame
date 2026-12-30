using System.Xml.Serialization;

namespace CoreEssentials.Assets;

/// <summary>
/// XML representation of a <see cref="ParticleEffect"/> asset. Flat on purpose: every
/// property maps straight to a child element, colors use the "R,G,B[,A]" form understood
/// by the scene serializer. Sizes are game units, not texture pixels.
/// </summary>
[XmlRoot("ParticleEffectData", Namespace = "https://schemas.coreessentials.monogame/2025/particleeffect")]
public class ParticleEffectDataXml
{
    /// <summary>The texture drawn for each particle (e.g. "Particles/shard").</summary>
    public string? Texture { get; set; }

    /// <summary>Maximum number of simultaneously live particles (pool size).</summary>
    public int MaxParticles { get; set; } = 64;

    /// <summary>Particles emitted per burst.</summary>
    public int BurstCount { get; set; } = 16;

    /// <summary>Minimum particle lifetime in seconds.</summary>
    public float LifetimeMin { get; set; } = 0.3f;

    /// <summary>Maximum particle lifetime in seconds.</summary>
    public float LifetimeMax { get; set; } = 0.7f;

    /// <summary>Minimum initial speed in game units per second.</summary>
    public float SpeedMin { get; set; } = 80f;

    /// <summary>Maximum initial speed in game units per second.</summary>
    public float SpeedMax { get; set; } = 260f;

    /// <summary>Emission cone in degrees (360 = full circle, 0 = single direction).</summary>
    public float SpreadDegrees { get; set; } = 360f;

    /// <summary>Initial heading in degrees (0 = +X, positive rotates toward +Y).</summary>
    public float DirectionDegrees { get; set; } = 0f;

    /// <summary>Downward acceleration in game units per second squared (0 = weightless).</summary>
    public float Gravity { get; set; } = 0f;

    /// <summary>Exponential velocity damping per second (0 = no drag).</summary>
    public float Drag { get; set; } = 0f;

    /// <summary>Particle size in game units at birth.</summary>
    public float StartSize { get; set; } = 12f;

    /// <summary>Particle size in game units at the end of its life.</summary>
    public float EndSize { get; set; } = 0f;

    /// <summary>Color at birth ("R,G,B" or "R,G,B,A").</summary>
    public string? StartColor { get; set; }

    /// <summary>Color at mid-life ("R,G,B" or "R,G,B,A"); omitted = lerp start→end.</summary>
    public string? MidColor { get; set; }

    /// <summary>Color at the end of life ("R,G,B" or "R,G,B,A").</summary>
    public string? EndColor { get; set; }
}
