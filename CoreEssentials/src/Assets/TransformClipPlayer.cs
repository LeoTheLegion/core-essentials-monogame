using System;
using Microsoft.Xna.Framework;

namespace CoreEssentials.Assets;

/// <summary>
/// Plays a <see cref="TransformClip"/> over time, mirroring <see cref="AnimationState"/>
/// for sprite frames. Call <see cref="Update"/> each frame and apply the returned
/// <see cref="TransformSample"/> to an entity's transform.
/// </summary>
public class TransformClipPlayer
{
    private float _time;
    private float _speed = 1.0f;
    private bool _isPlaying = true;
    private bool _isLooping = true;

    /// <summary>
    /// Raised when a non-looping clip reaches its end. The argument is the clip that completed.
    /// </summary>
    public event EventHandler<TransformClip>? ClipCompleted;

    /// <summary>Gets the clip being played.</summary>
    public TransformClip Clip { get; }

    /// <summary>Gets the current playback time in seconds.</summary>
    public float Time => _time;

    /// <summary>
    /// Gets or sets the playback speed multiplier. Values greater than 1 are faster;
    /// clamped to a minimum of 0.01.
    /// </summary>
    public float Speed
    {
        get => _speed;
        set => _speed = Math.Max(0.01f, value);
    }

    /// <summary>Gets or sets whether the clip is playing.</summary>
    public bool IsPlaying
    {
        get => _isPlaying;
        set => _isPlaying = value;
    }

    /// <summary>Gets or sets whether the clip loops when it reaches its end.</summary>
    public bool IsLooping
    {
        get => _isLooping;
        set => _isLooping = value;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TransformClipPlayer"/> class.
    /// </summary>
    /// <param name="clip">The clip to play.</param>
    public TransformClipPlayer(TransformClip clip)
    {
        Clip = clip ?? throw new ArgumentNullException(nameof(clip));
    }

    /// <summary>
    /// Advances playback and returns the sampled transform at the new time.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    public TransformSample Update(GameTime gameTime)
    {
        if (_isPlaying && Clip.HasKeyframes)
        {
            _time += (float)gameTime.ElapsedGameTime.TotalSeconds * _speed;
            if (_time >= Clip.Duration)
            {
                if (_isLooping)
                {
                    _time %= Clip.Duration;
                }
                else
                {
                    _time = Clip.Duration;
                    _isPlaying = false;
                    ClipCompleted?.Invoke(this, Clip);
                }
            }
        }

        return Clip.Sample(_time);
    }

    /// <summary>Plays the clip from the current time.</summary>
    public void Play() => _isPlaying = true;

    /// <summary>Pauses the clip at the current time.</summary>
    public void Pause() => _isPlaying = false;

    /// <summary>Stops the clip and resets to the first keyframe.</summary>
    public void Stop()
    {
        _isPlaying = false;
        _time = 0f;
    }

    /// <summary>Restarts the clip from the first keyframe and plays it.</summary>
    public void Reset()
    {
        _time = 0f;
        _isPlaying = true;
    }

    /// <summary>Sets the playback time directly, clamped to the clip duration.</summary>
    /// <param name="time">The time in seconds from the start of the clip.</param>
    public void SetTime(float time) => _time = Math.Clamp(time, 0f, Clip.Duration);
}
