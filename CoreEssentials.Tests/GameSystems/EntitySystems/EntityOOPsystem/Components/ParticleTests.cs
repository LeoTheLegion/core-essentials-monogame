using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPSystem.Components;

public class ParticleTests
{
    [Fact]
    public void NormalizedLife_ZeroLifetime_IsOne()
    {
        var particle = new Particle { Age = 0f, Lifetime = 0f };

        Assert.Equal(1f, particle.NormalizedLife);
        Assert.False(particle.IsAlive);
    }

    [Fact]
    public void NormalizedLife_ClampsPastEnd()
    {
        var particle = new Particle { Age = 2f, Lifetime = 1f };

        Assert.Equal(1f, particle.NormalizedLife);
    }

    [Fact]
    public void NormalizedLife_ClampsBeforeStart()
    {
        var particle = new Particle { Age = -1f, Lifetime = 1f };

        Assert.Equal(0f, particle.NormalizedLife);
    }

    [Fact]
    public void IsAlive_IsFalseAtLifetime()
    {
        var particle = new Particle { Age = 1f, Lifetime = 1f };

        Assert.False(particle.IsAlive);
    }
}
