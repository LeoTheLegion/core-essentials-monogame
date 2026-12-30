using System;
using CoreEssentials.Assets;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components;
using Microsoft.Xna.Framework;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Drives the owning entity's position, rotation and scale from a <see cref="TransformClip"/>
/// — the Unity-style keyframe counterpart to <see cref="AnimationComponent"/>, which only
/// advances sprite frames. Each frame the current sample is written into the entity's
/// local transform (<see cref="Entity.Position"/>, <see cref="Entity.Rotation"/>,
/// <see cref="Entity.Scale"/>); channels the clip does not animate are left untouched.
/// </summary>
public class TransformAnimationComponent : EntityComponent
{
    private TransformClipPlayer? _player;

    /// <summary>
    /// Gets or sets the asset name of a transform clip to load via the
    /// <see cref="AssetManager"/> (e.g. "Animations/pop_in.xml"). When set,
    /// <see cref="OnAttach"/> loads it and starts playing it. Only applied when no clip
    /// has already been assigned in code.
    /// </summary>
    public string ClipAsset { get; set; } = "";

    /// <summary>Gets the player driving the current clip, or null if none is loaded.</summary>
    public TransformClipPlayer? Player => _player;

    /// <summary>Gets the clip currently being played, or null if none is loaded.</summary>
    public TransformClip? Clip => _player?.Clip;

    /// <summary>
    /// Raised when a non-looping clip reaches its end. The argument is the clip that completed.
    /// </summary>
    public event EventHandler<TransformClip>? ClipCompleted;

    /// <summary>
    /// Called when the component is attached to an entity. Loads and plays a declaratively
    /// declared <see cref="ClipAsset"/> (if any).
    /// </summary>
    public override void OnAttach()
    {
        base.OnAttach();

        if (!string.IsNullOrWhiteSpace(ClipAsset) && _player == null)
        {
            try
            {
                var asset = AssetManager.LoadAsset<TransformClipAsset>(ClipAsset);
                if (asset.Clip != null)
                    SetClip(asset.Clip);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TransformAnimationComponent] Could not load clip asset '{ClipAsset}': {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Sets the clip to play, restarting from the first keyframe.
    /// </summary>
    /// <param name="clip">The clip to play.</param>
    public void SetClip(TransformClip clip)
    {
        if (clip == null)
            throw new ArgumentNullException(nameof(clip));

        _player = new TransformClipPlayer(clip);
        _player.ClipCompleted += (_, completed) => ClipCompleted?.Invoke(this, completed);
    }

    /// <summary>Plays the current clip from its first keyframe.</summary>
    public void Play() => _player?.Reset();

    /// <summary>Pauses the current clip at its current time.</summary>
    public void Pause() => _player?.Pause();

    /// <summary>Stops the current clip and resets to the first keyframe.</summary>
    public void Stop() => _player?.Stop();

    /// <summary>
    /// Sets whether the current clip loops when it reaches its end.
    /// </summary>
    /// <param name="looping">True to loop; false to stop on the last keyframe and raise <see cref="ClipCompleted"/>.</param>
    public void SetLooping(bool looping)
    {
        if (_player == null)
            throw new InvalidOperationException("No clip is loaded.");
        _player.IsLooping = looping;
    }

    /// <summary>
    /// Sets the playback speed of the current clip.
    /// </summary>
    /// <param name="speed">The speed multiplier (values &gt; 1 are faster).</param>
    public void SetSpeed(float speed)
    {
        if (_player == null)
            throw new InvalidOperationException("No clip is loaded.");
        _player.Speed = speed;
    }

    /// <summary>
    /// Advances the current clip and applies the sampled transform to the owning entity.
    /// </summary>
    public override void Update(GameTime gameTime)
    {
        if (_player == null || Owner == null)
            return;

        var sample = _player.Update(gameTime);
        if (sample.Position.HasValue)
            Owner.SetLocalPosition(sample.Position.Value);
        if (sample.Rotation.HasValue)
            Owner.SetLocalRotation(sample.Rotation.Value);
        if (sample.Scale.HasValue)
            Owner.Scale = sample.Scale.Value;
    }
}
