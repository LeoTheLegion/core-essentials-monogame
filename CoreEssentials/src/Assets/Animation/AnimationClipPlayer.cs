using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace CoreEssentials.Assets;

/// <summary>
/// Plays an <see cref="AnimationClip"/> over time, mirroring
/// <see cref="TransformClipPlayer"/> for the curve-based clip model.
/// Call <see cref="Update"/> each frame and apply the returned
/// <see cref="TrackSample"/>s to the bound entities.
/// </summary>
public class AnimationClipPlayer
{
    private float _time;
    private float _speed = 1f;
    private bool _isPlaying = true;
    private bool _isLooping;
    private bool _completed;
    private int _direction = 1;

    /// <summary>
    /// Raised when a non-looping clip reaches its end. The argument is the clip that completed.
    /// </summary>
    public event EventHandler<AnimationClip>? ClipCompleted;

    /// <summary>Raised when playback crosses an <see cref="AnimationEvent"/> time during <see cref="Update"/>.</summary>
    public event EventHandler<AnimationEvent>? AnimationEventFired;

    /// <summary>Gets the clip being played.</summary>
    public AnimationClip Clip { get; }

    /// <summary>Gets the current playback time in seconds.</summary>
    public float Time => _time;

    /// <summary>Gets the current playback time as a fraction of <see cref="AnimationClip.Length"/>, or 0 when the clip length is not positive.</summary>
    public float NormalizedTime => Clip.Length <= 0f ? 0f : _time / Clip.Length;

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

    /// <summary>
    /// Gets or sets whether the clip loops when it reaches its end. Initially derived
    /// from the clip's <see cref="WrapMode"/> (<see cref="WrapMode.Loop"/> and
    /// <see cref="WrapMode.PingPong"/> loop; <see cref="WrapMode.Once"/> and
    /// <see cref="WrapMode.ClampForever"/> play once). Setting it to false makes a
    /// looping wrap mode play once and raise <see cref="ClipCompleted"/> instead.
    /// </summary>
    public bool IsLooping
    {
        get => _isLooping;
        set => _isLooping = value;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimationClipPlayer"/> class.
    /// </summary>
    /// <param name="clip">The clip to play.</param>
    public AnimationClipPlayer(AnimationClip clip)
    {
        Clip = clip ?? throw new ArgumentNullException(nameof(clip));
        _isLooping = Clip.WrapMode == WrapMode.Loop || Clip.WrapMode == WrapMode.PingPong;
    }

    /// <summary>
    /// Advances playback and returns the sampled tracks at the new time.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    public IReadOnlyList<TrackSample> Update(GameTime gameTime)
    {
        if (!_isPlaying || Clip.Length <= 0f)
            return Clip.Sample(Clip.Length <= 0f ? 0f : _time);

        float delta = (float)gameTime.ElapsedGameTime.TotalSeconds * _speed;
        float previous = _time;

        if (Clip.WrapMode == WrapMode.PingPong && _isLooping)
        {
            AdvancePingPong(delta);
        }
        else if (Clip.WrapMode == WrapMode.Loop && _isLooping)
        {
            AdvanceLoop(delta, previous);
        }
        else
        {
            AdvanceOnce(delta, previous);
        }

        return Clip.Sample(_time);
    }

    /// <summary>Plays the clip from the current time, or from the start when the clip has completed.</summary>
    public void Play()
    {
        if (_completed)
        {
            _time = 0f;
            _direction = 1;
            _completed = false;
        }
        _isPlaying = true;
    }

    /// <summary>Pauses the clip at the current time.</summary>
    public void Pause() => _isPlaying = false;

    /// <summary>Stops the clip and resets to the start.</summary>
    public void Stop()
    {
        _isPlaying = false;
        _time = 0f;
        _direction = 1;
        _completed = false;
    }

    /// <summary>Restarts the clip from the start and plays it.</summary>
    public void Reset()
    {
        _time = 0f;
        _direction = 1;
        _completed = false;
        _isPlaying = true;
    }

    /// <summary>Sets the playback time directly, clamped to the clip length. No events fire on seek.</summary>
    /// <param name="time">The time in seconds from the start of the clip.</param>
    public void SetTime(float time)
    {
        _time = Math.Clamp(time, 0f, Math.Max(0f, Clip.Length));
        _completed = false;
    }

    /// <summary>
    /// Samples the clip at <paramref name="time"/> without changing playback state.
    /// </summary>
    /// <param name="time">The time to sample, in seconds from the start of the clip.</param>
    public IReadOnlyList<TrackSample> SampleAnimation(float time) => Clip.Sample(time);

    private void AdvanceOnce(float delta, float previous)
    {
        float raw = previous + delta;
        if (raw >= Clip.Length)
        {
            FireForward(previous, Clip.Length);
            _time = Clip.Length;
            _isPlaying = false;
            if (!_completed)
            {
                _completed = true;
                ClipCompleted?.Invoke(this, Clip);
            }
        }
        else
        {
            FireForward(previous, raw);
            _time = raw;
        }
    }

    private void AdvanceLoop(float delta, float previous)
    {
        float raw = previous + delta;
        if (raw < Clip.Length)
        {
            FireForward(previous, raw);
            _time = raw;
            return;
        }

        int wraps = (int)Math.Floor(raw / Clip.Length);
        float current = raw - wraps * Clip.Length;

        FireEvents(e => e.Time > previous && e.Time < Clip.Length);
        for (int i = 0; i < wraps - 1; i++)
            FireEvents(e => e.Time >= 0f && e.Time < Clip.Length);
        FireEvents(e => e.Time >= 0f && e.Time <= current);
        _time = current;
    }

    private void AdvancePingPong(float delta)
    {
        float remaining = delta;
        float current = _time;
        int direction = _direction;
        while (remaining > 0f)
        {
            if (direction > 0)
            {
                float distance = Clip.Length - current;
                if (remaining <= distance)
                {
                    FireForward(current, current + remaining);
                    current += remaining;
                    remaining = 0f;
                }
                else
                {
                    FireForward(current, Clip.Length);
                    remaining -= distance;
                    current = Clip.Length;
                    direction = -1;
                }
            }
            else
            {
                if (remaining <= current)
                {
                    FireBackward(current - remaining, current);
                    current -= remaining;
                    remaining = 0f;
                }
                else
                {
                    FireBackward(0f, current);
                    remaining -= current;
                    current = 0f;
                    direction = 1;
                }
            }
        }
        _time = current;
        _direction = direction;
    }

    private void FireForward(float fromExclusive, float toInclusive)
        => FireEvents(e => e.Time > fromExclusive && e.Time <= toInclusive);

    private void FireBackward(float fromInclusive, float toExclusive)
    {
        for (int i = Clip.Events.Count - 1; i >= 0; i--)
        {
            var animationEvent = Clip.Events[i];
            if (animationEvent.Time >= fromInclusive && animationEvent.Time < toExclusive)
                AnimationEventFired?.Invoke(this, animationEvent);
        }
    }

    private void FireEvents(Func<AnimationEvent, bool> predicate)
    {
        foreach (var animationEvent in Clip.Events)
        {
            if (predicate(animationEvent))
                AnimationEventFired?.Invoke(this, animationEvent);
        }
    }
}
