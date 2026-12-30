using System;
using CoreEssentials.Assets;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components;
using CoreEssentials.Utils;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Emits pooled particles from an XML-declared <see cref="ParticleEffect"/>.
/// Particles integrate velocity with gravity and drag, then shrink and fade along
/// the effect's size/color curves. All state lives in one pre-sized array — bursts
/// never allocate. A one-shot burst (the typical effect prefab) destroys its owner
/// once every particle is dead; continuous emitters set <see cref="EmitPerSecond"/>
/// instead of <see cref="BurstCount"/> and stay alive until stopped.
/// </summary>
public class ParticleSystemComponent : EntityComponent, IDrawableComponent
{
    /// <summary>Gets or sets the particle effect behaviour.</summary>
    public ParticleEffect? Effect { get; set; }

    /// <summary>
    /// Asset name of a particle effect to resolve through the <see cref="AssetManager"/>
    /// on attach (unless <see cref="Effect"/> was already assigned in code).
    /// </summary>
    public string EffectAsset { get; set; } = "";

    /// <summary>Particles emitted per burst, overriding the effect's <see cref="ParticleEffect.BurstCount"/> when positive.</summary>
    public int BurstCount { get; set; } = -1;

    /// <summary>When positive, emits this many particles per second; 0 keeps the emitter one-shot.</summary>
    public float EmitPerSecond { get; set; } = 0f;

    /// <summary>Emits a starter burst when the component attaches.</summary>
    public bool AutoEmitOnAttach { get; set; } = true;

    /// <summary>Destroys the owner once every particle is dead and no continuous emission is active.</summary>
    public bool SelfDestructWhenDone { get; set; } = true;

    /// <summary>Z-layer effects should render on, above the world grid.</summary>
    public int ZLayer { get; set; } = 20;

    private Particle[] _particles = Array.Empty<Particle>();
    private int _liveCount;
    private float _emitAccumulator;

    /// <summary>Returns the number of currently live particles.</summary>
    public int LiveCount => _liveCount;

    // Test seam: read pooled particle state without a GraphicsDevice.
    internal Particle TestParticleAt(int index) => _particles[index];

    /// <summary>Resolves <see cref="EffectAsset"/> (if set) and guarantees effect rendering setup on attach.</summary>
    public override void OnAttach()
    {
        base.OnAttach();

        if (!string.IsNullOrWhiteSpace(EffectAsset) && Effect == null)
        {
            try
            {
                Effect = AssetManager.LoadAsset<ParticleEffect>(EffectAsset);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ParticleSystemComponent] Could not load particle effect '{EffectAsset}': {ex.Message}");
            }
        }

        if (Effect == null)
            return;

        _particles = new Particle[Math.Max(1, Effect.MaxParticles)];

        if (Owner != null && Effect.Texture != null)
        {
            // Batch by the effect's texture and render above the world (see EntitySystem grouping).
            Owner.RegisterForInstancedRendering(Effect.Texture);
            Owner.SetZLayer(ZLayer);
        }

        if (Owner != null && !Owner.DeferringComponentAttach)
            EnsureShaderComponent(Owner);

        if (AutoEmitOnAttach)
            EmitBurst();
    }

    /// <summary>Emits a burst of particles at the owner's current position.</summary>
    /// <param name="count">Particles to emit; defaults to the effect's burst count.</param>
    public void EmitBurst(int count = -1)
    {
        if (Effect == null || Owner == null)
            return;

        int toEmit = count > 0 ? count : BurstCount > 0 ? BurstCount : Effect.BurstCount;
        for (int i = 0; i < toEmit; i++)
            EmitOne();
    }

    /// <summary>Advances live particles and handles continuous emission and lifetime.</summary>
    /// <param name="gameTime">Provides the elapsed time for this frame.</param>
    public override void Update(GameTime gameTime)
    {
        if (Owner == null || Owner.Destroyed || Effect == null)
            return;

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (EmitPerSecond > 0f)
        {
            _emitAccumulator += EmitPerSecond * dt;
            int whole = (int)_emitAccumulator;
            _emitAccumulator -= whole;
            for (int i = 0; i < whole; i++)
                EmitOne();
        }

        for (int i = 0; i < _liveCount; i++)
        {
            ref var particle = ref _particles[i];
            particle.Age += dt;
            if (!particle.IsAlive)
            {
                // Swap the last live particle into the dead slot and re-examine it.
                _liveCount--;
                _particles[i] = _particles[_liveCount];
                i--;
                continue;
            }

            particle.Velocity.Y += Effect.Gravity * dt;
            if (Effect.Drag > 0f)
            {
                float damping = MathF.Exp(-Effect.Drag * dt);
                particle.Velocity *= damping;
            }
            particle.Position += particle.Velocity * dt;
            particle.Rotation += particle.Spin * dt;
        }

        if (SelfDestructWhenDone && EmitPerSecond <= 0f && _liveCount == 0)
            Owner.Destroy();
    }

    /// <summary>Draws every live particle into the currently open batch.</summary>
    /// <param name="spriteBatch">The SpriteBatch used for drawing.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (Owner == null || Effect == null || Effect.Texture?.Texture == null)
            return;

        var texture = Effect.Texture.Texture;
        Vector2 textureSize = new Vector2(texture.Width, texture.Height);
        Vector2 center = textureSize / 2f;

        for (int i = 0; i < _liveCount; i++)
        {
            var particle = _particles[i];
            float size = Effect.SampleSize(particle.NormalizedLife);
            if (size <= 0f)
                continue;
            // Size is in game units; the texture only supplies the shape.
            spriteBatch.Draw(texture, particle.Position, null,
                Effect.SampleColor(particle.NormalizedLife),
                particle.Rotation, center, new Vector2(size / textureSize.X, size / textureSize.Y), SpriteEffects.None, 0f);
        }
    }

    private void EmitOne()
    {
        if (Effect == null || Owner == null || _liveCount >= _particles.Length)
            return;

        float angle = MathHelper.ToRadians(Effect.DirectionDegrees)
            + (GameRandom.NextFloat() - 0.5f) * MathHelper.ToRadians(Effect.SpreadDegrees);
        float speed = GameRandom.NextFloat(Effect.SpeedMin, Effect.SpeedMax);

        _particles[_liveCount++] = new Particle
        {
            Position = Owner.Position,
            Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed,
            Age = 0f,
            Lifetime = GameRandom.NextFloat(Effect.LifetimeMin, Effect.LifetimeMax),
            Rotation = GameRandom.NextFloat() * MathF.PI * 2f,
            Spin = GameRandom.NextFloat(-6f, 6f),
        };
    }

    // Mirrors SpriteComponent's auto-created no-effect shader so the effect run
    // participates in the world batch like every other sprite draw. Internal so the
    // prefab finish pass can call it once deferred attaches have completed.
    internal static ShaderComponent EnsureShaderComponent(Entity owner)
    {
        if (owner.TryGetComponent<ShaderComponent>(out var existing) && existing != null)
            return existing;

        var created = new ShaderComponent();
        owner.AddComponent(created);
        return created;
    }
}
