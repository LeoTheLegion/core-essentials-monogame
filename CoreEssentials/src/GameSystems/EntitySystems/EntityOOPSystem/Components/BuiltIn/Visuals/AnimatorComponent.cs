using System;
using System.Collections.Generic;
using System.Globalization;
using CoreEssentials.Assets;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components;
using Microsoft.Xna.Framework;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Snapshot of the currently active animator state, returned by
/// <see cref="AnimatorComponent.GetCurrentAnimatorStateInfo"/>.
/// </summary>
public class AnimatorStateInfo
{
    /// <summary>Gets the name of the current state, or null when no state is active.</summary>
    public string? StateName { get; }

    /// <summary>Gets the name of the current state, or null when no state is active. Alias for <see cref="StateName"/>.</summary>
    public string? ShortStateName => StateName;

    /// <summary>Gets the current playback time as a fraction of the clip length (0 to 1).</summary>
    public float NormalizedTime { get; }

    /// <summary>Gets the length of the current clip in seconds.</summary>
    public float Length { get; }

    /// <summary>Gets whether the current clip loops.</summary>
    public bool Loop { get; }

    /// <summary>Gets the playback speed multiplier.</summary>
    public float Speed { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimatorStateInfo"/> class.
    /// </summary>
    /// <param name="stateName">The name of the current state.</param>
    /// <param name="normalizedTime">The current playback time as a fraction of the clip length.</param>
    /// <param name="length">The length of the current clip in seconds.</param>
    /// <param name="loop">Whether the current clip loops.</param>
    /// <param name="speed">The playback speed multiplier.</param>
    public AnimatorStateInfo(string? stateName, float normalizedTime, float length, bool loop, float speed)
    {
        StateName = stateName;
        NormalizedTime = normalizedTime;
        Length = length;
        Loop = loop;
        Speed = speed;
    }
}

/// <summary>
/// Drives an <see cref="AnimatorControllerAsset"/>: typed parameters gate transitions between
/// states, each backed by an <see cref="AnimationClip"/> played with an
/// <see cref="AnimationClipPlayer"/> and bound by path to entities in the owner subtree.
/// Track paths resolve against <see cref="Entity.Children"/> by child
/// <see cref="Entity.Id"/> (first match), <c>""</c> meaning the owner itself; unresolvable
/// paths are skipped silently. State clips are loaded through the <see cref="AssetManager"/>
/// unless overridden with <see cref="RegisterStateClip"/> or <see cref="SetStateClip"/>.
/// Sprite-frame states stay with <see cref="AnimationComponent"/>; this component only
/// applies <c>localPosition</c>/<c>localRotation</c>/<c>localScale</c> tracks.
/// </summary>
public class AnimatorComponent : EntityComponent
{
    private sealed class PlayerBinding
    {
        public required AnimatorState State { get; init; }
        public required AnimationClipPlayer Player { get; init; }
        public required Dictionary<string, Entity> Paths { get; init; }
    }

    private readonly Dictionary<string, AnimatorState> _states = new();
    private readonly Dictionary<string, AnimationClip> _registeredClips = new();
    private readonly Dictionary<string, AnimationClip> _loadedClips = new();
    private readonly Dictionary<string, bool> _boolValues = new();
    private readonly Dictionary<string, int> _intValues = new();
    private readonly Dictionary<string, float> _floatValues = new();
    private readonly HashSet<string> _triggers = new(StringComparer.Ordinal);
    private AnimatorControllerAsset? _controller;
    private PlayerBinding? _current;
    private PlayerBinding? _outgoing;
    private float _blendDuration;
    private float _blendElapsed;
    private bool _blending;

    /// <summary>
    /// Raised when playback crosses an <see cref="AnimationEvent"/> time in the current or,
    /// during a crossfade, the outgoing clip. The argument is the fired event.
    /// </summary>
    public event EventHandler<AnimationEvent>? AnimationEventFired;

    /// <summary>
    /// Raised when a non-looping clip reaches its end. The argument is the clip that completed.
    /// </summary>
    public event EventHandler<AnimationClip>? ClipCompleted;

    /// <summary>
    /// Raised whenever a state is entered, including the default state on attach and
    /// crossfade targets. The argument describes the newly entered state.
    /// </summary>
    public event EventHandler<AnimatorStateInfo>? StateChanged;

    /// <summary>
    /// Gets or sets the asset name of an <see cref="AnimatorControllerAsset"/> to load via
    /// the <see cref="AssetManager"/> (e.g. "Animations/character.xml"). When set,
    /// <see cref="OnAttach"/> loads it and, unless <see cref="PlayOnAttach"/> is false,
    /// starts playing its default state.
    /// </summary>
    public string ControllerAsset { get; set; } = "";

    /// <summary>
    /// Gets or sets whether the default state starts playing when the controller loads in
    /// <see cref="OnAttach"/>. Defaults to true.
    /// </summary>
    public bool PlayOnAttach { get; set; } = true;

    /// <summary>Gets the loaded controller, or null before <see cref="SetController"/> or an <see cref="OnAttach"/> load.</summary>
    public AnimatorControllerAsset? Controller => _controller;

    /// <summary>Gets the name of the current state, or null when no state is active.</summary>
    public string? CurrentStateName => _current?.State.Name;

    /// <summary>Gets the player driving the current state, or null when no state is active.</summary>
    public AnimationClipPlayer? CurrentPlayer => _current?.Player;

    /// <summary>Initializes a new instance of the <see cref="AnimatorComponent"/> class.</summary>
    public AnimatorComponent()
    {
    }

    /// <summary>
    /// Called when the component is attached to an entity. Loads <see cref="ControllerAsset"/>
    /// (if any) and enters its default state unless <see cref="PlayOnAttach"/> is false.
    /// Load failures are logged and do not block attachment.
    /// </summary>
    public override void OnAttach()
    {
        base.OnAttach();

        if (!string.IsNullOrWhiteSpace(ControllerAsset))
        {
            try
            {
                SetController(AssetManager.LoadAsset<AnimatorControllerAsset>(ControllerAsset));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AnimatorComponent] Could not load animator controller '{ControllerAsset}': {ex.Message}");
                return;
            }
        }

        if (PlayOnAttach && _controller?.DefaultStateName is { } defaultState)
            Play(defaultState);
    }

    /// <summary>
    /// Installs a controller built in code (or already loaded) and resets parameters to
    /// their defaults, clearing any active state. State clips still resolve lazily through
    /// <see cref="RegisterStateClip"/> overrides or the <see cref="AssetManager"/> on entry;
    /// controllers installed without clip assets keep working through overrides only.
    /// </summary>
    /// <param name="controller">The controller to install.</param>
    public void SetController(AnimatorControllerAsset controller)
    {
        if (controller == null)
            throw new ArgumentNullException(nameof(controller));

        _controller = controller;
        _states.Clear();
        foreach (var state in controller.States)
            _states[state.Name] = state;

        _boolValues.Clear();
        _intValues.Clear();
        _floatValues.Clear();
        _triggers.Clear();
        foreach (var definition in controller.Parameters.Values)
        {
            switch (definition.Type)
            {
                case AnimatorParameterType.Bool:
                    _boolValues[definition.Name] = definition.BoolValue;
                    break;
                case AnimatorParameterType.Int:
                    _intValues[definition.Name] = definition.IntValue;
                    break;
                case AnimatorParameterType.Float:
                    _floatValues[definition.Name] = definition.FloatValue;
                    break;
            }
        }

        _current = null;
        _outgoing = null;
        _blending = false;
        _blendElapsed = 0f;
        _blendDuration = 0f;
    }

    /// <summary>
    /// Registers a code-supplied clip for a state, overriding the clip loaded from the
    /// state's <see cref="AnimatorState.ClipAsset"/> path. Unregistered states load
    /// through the <see cref="AssetManager"/> on entry.
    /// </summary>
    /// <param name="stateName">The state name to override.</param>
    /// <param name="clip">The clip to play for that state.</param>
    public void RegisterStateClip(string stateName, AnimationClip clip)
    {
        if (string.IsNullOrWhiteSpace(stateName))
            throw new ArgumentException("State name cannot be null or empty.", nameof(stateName));
        if (clip == null)
            throw new ArgumentNullException(nameof(clip));

        _registeredClips[stateName] = clip;
    }

    /// <summary>
    /// Alias for <see cref="RegisterStateClip"/>: registers a code-supplied clip for a state,
    /// overriding the clip loaded from the state's <see cref="AnimatorState.ClipAsset"/> path.
    /// </summary>
    /// <param name="stateName">The state name to override.</param>
    /// <param name="clip">The clip to play for that state.</param>
    public void SetStateClip(string stateName, AnimationClip clip) => RegisterStateClip(stateName, clip);

    /// <summary>Sets a bool parameter.</summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The value to set.</param>
    /// <exception cref="ArgumentException">Thrown when the parameter is missing or not a bool.</exception>
    public void SetBool(string name, bool value)
    {
        RequireParameter(name, AnimatorParameterType.Bool);
        _boolValues[name] = value;
    }

    /// <summary>Sets an integer parameter.</summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The value to set.</param>
    /// <exception cref="ArgumentException">Thrown when the parameter is missing or not an int.</exception>
    public void SetInteger(string name, int value)
    {
        RequireParameter(name, AnimatorParameterType.Int);
        _intValues[name] = value;
    }

    /// <summary>Sets a float parameter.</summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The value to set.</param>
    /// <exception cref="ArgumentException">Thrown when the parameter is missing or not a float.</exception>
    public void SetFloat(string name, float value)
    {
        RequireParameter(name, AnimatorParameterType.Float);
        _floatValues[name] = value;
    }

    /// <summary>Sets a trigger parameter. It stays set until a transition consumes it or <see cref="ResetTrigger"/> clears it.</summary>
    /// <param name="name">The parameter name.</param>
    /// <exception cref="ArgumentException">Thrown when the parameter is missing or not a trigger.</exception>
    public void SetTrigger(string name)
    {
        RequireParameter(name, AnimatorParameterType.Trigger);
        _triggers.Add(name);
    }

    /// <summary>Clears a trigger parameter so pending transitions using it are not taken.</summary>
    /// <param name="name">The parameter name.</param>
    /// <exception cref="ArgumentException">Thrown when the parameter is missing or not a trigger.</exception>
    public void ResetTrigger(string name)
    {
        RequireParameter(name, AnimatorParameterType.Trigger);
        _triggers.Remove(name);
    }

    /// <summary>Gets whether a trigger parameter is currently set.</summary>
    /// <param name="name">The parameter name.</param>
    /// <exception cref="ArgumentException">Thrown when the parameter is missing or not a trigger.</exception>
    public bool GetTriggerState(string name)
    {
        RequireParameter(name, AnimatorParameterType.Trigger);
        return _triggers.Contains(name);
    }

    /// <summary>Gets a bool parameter's value, or its default when no controller is loaded.</summary>
    /// <param name="name">The parameter name.</param>
    /// <exception cref="ArgumentException">Thrown when a controller is loaded and the parameter is missing or not a bool.</exception>
    public bool GetBool(string name)
    {
        if (_controller == null)
            return false;
        RequireParameter(name, AnimatorParameterType.Bool);
        return _boolValues.TryGetValue(name, out var value) ? value : _controller.Parameters[name].BoolValue;
    }

    /// <summary>Gets an integer parameter's value, or its default when no controller is loaded.</summary>
    /// <param name="name">The parameter name.</param>
    /// <exception cref="ArgumentException">Thrown when a controller is loaded and the parameter is missing or not an int.</exception>
    public int GetInteger(string name)
    {
        if (_controller == null)
            return 0;
        RequireParameter(name, AnimatorParameterType.Int);
        return _intValues.TryGetValue(name, out var value) ? value : _controller.Parameters[name].IntValue;
    }

    /// <summary>Gets a float parameter's value, or its default when no controller is loaded.</summary>
    /// <param name="name">The parameter name.</param>
    /// <exception cref="ArgumentException">Thrown when a controller is loaded and the parameter is missing or not a float.</exception>
    public float GetFloat(string name)
    {
        if (_controller == null)
            return 0f;
        RequireParameter(name, AnimatorParameterType.Float);
        return _floatValues.TryGetValue(name, out var value) ? value : _controller.Parameters[name].FloatValue;
    }

    /// <summary>Gets whether a parameter with the given name exists in the loaded controller.</summary>
    /// <param name="name">The parameter name.</param>
    public bool HasParameter(string name) => _controller != null && name != null && _controller.Parameters.ContainsKey(name);

    /// <summary>Gets whether a state with the given name exists in the loaded controller.</summary>
    /// <param name="name">The state name.</param>
    public bool HasState(string name) => name != null && _states.ContainsKey(name);

    /// <summary>
    /// Enters the named state. With a non-positive <paramref name="fadeDuration"/> the switch
    /// is immediate; otherwise a crossfade blends from the current player over the duration.
    /// </summary>
    /// <param name="stateName">The state to enter.</param>
    /// <param name="fadeDuration">Crossfade duration in seconds; 0 switches immediately.</param>
    /// <exception cref="KeyNotFoundException">Thrown when no state with the given name exists.</exception>
    public void Play(string stateName, float fadeDuration = 0f)
    {
        if (stateName == null || !_states.TryGetValue(stateName, out var state))
            throw new KeyNotFoundException($"No animator state named '{stateName}'.");

        EnterState(state, fadeDuration);
    }

    /// <summary>
    /// Crossfades to the named state over <paramref name="duration"/> seconds.
    /// Alias for <see cref="Play(string, float)"/>.
    /// </summary>
    /// <param name="stateName">The state to enter.</param>
    /// <param name="duration">Crossfade duration in seconds.</param>
    public void CrossFade(string stateName, float duration) => Play(stateName, duration);

    /// <summary>Pauses the current player (and the outgoing player during a crossfade).</summary>
    public void Pause()
    {
        _current?.Player.Pause();
        _outgoing?.Player.Pause();
    }

    /// <summary>Stops the current player (and the outgoing player during a crossfade) and resets it to the start.</summary>
    public void Stop()
    {
        _current?.Player.Stop();
        _outgoing?.Player.Stop();
        _outgoing = null;
        _blending = false;
        _blendElapsed = 0f;
        _blendDuration = 0f;
    }

    /// <summary>
    /// Returns a snapshot of the current state, or a zeroed snapshot with a null name
    /// when no state is active.
    /// </summary>
    public AnimatorStateInfo GetCurrentAnimatorStateInfo()
    {
        if (_current == null)
            return new AnimatorStateInfo(null, 0f, 0f, false, 1f);

        var player = _current.Player;
        return new AnimatorStateInfo(_current.State.Name, player.NormalizedTime, player.Clip.Length, player.IsLooping, player.Speed);
    }

    /// <summary>Gets whether the named state is current and its player is playing.</summary>
    /// <param name="name">The state name.</param>
    public bool IsPlaying(string name) => _current != null && _current.State.Name == name && _current.Player.IsPlaying;

    /// <summary>
    /// Advances playback, evaluates transitions while the current player is playing, and
    /// applies sampled tracks to the owner subtree. No-ops when no controller or state is
    /// active. While a crossfade runs, both players advance and their samples are blended.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    public override void Update(GameTime gameTime)
    {
        if (_controller == null || _current == null || Owner == null)
            return;

        if (!_blending && _current.Player.IsPlaying && TryTakeTransition())
        {
            // The transition started either an immediate switch or a crossfade. When a
            // crossfade started, advance both players with this frame's time; when the
            // switch was immediate, the new player samples on the next frame. Either way
            // transitions are not re-evaluated in this frame.
            if (_blending)
                UpdateBlend(gameTime);
            return;
        }

        if (_blending)
        {
            UpdateBlend(gameTime);
            return;
        }

        var bindingBefore = _current;
        ApplySamples(_current.Player.Update(gameTime), _current.Paths);

        // Second chance for exit times crossed during this frame's advance (the player
        // may have reached the clip end and stopped). Only runs when the first check did
        // not take a transition; a taken transition is not re-evaluated this frame.
        if (ReferenceEquals(_current, bindingBefore) && !_blending
            && (_current.Player.IsPlaying || _current.Player.Time >= _current.Player.Clip.Length))
        {
            TryTakeTransition();
        }
    }

    private void UpdateBlend(GameTime gameTime)
    {
        if (_outgoing == null || _current == null)
            return;

        var outgoingSamples = _outgoing.Player.Update(gameTime);
        var incomingSamples = _current.Player.Update(gameTime);
        _blendElapsed += (float)gameTime.ElapsedGameTime.TotalSeconds;

        float t = _blendDuration <= 0f ? 1f : Math.Clamp(_blendElapsed / _blendDuration, 0f, 1f);
        ApplyBlended(outgoingSamples, incomingSamples, t, _outgoing.Paths, _current.Paths);

        if (t >= 1f)
        {
            _outgoing = null;
            _blending = false;
            _blendElapsed = 0f;
            _blendDuration = 0f;
        }
    }

    private void EnterState(AnimatorState state, float fadeDuration)
    {
        var clip = ResolveClip(state);
        if (clip == null)
        {
            Console.WriteLine($"[AnimatorComponent] Could not load clip '{state.ClipAsset}' for state '{state.Name}'; skipping state entry.");
            return;
        }

        var player = new AnimationClipPlayer(clip);
        if (state.Looping.HasValue)
            player.IsLooping = state.Looping.Value;
        if (state.Speed.HasValue)
            player.Speed = state.Speed.Value;

        player.AnimationEventFired += (_, animationEvent) => AnimationEventFired?.Invoke(this, animationEvent);
        player.ClipCompleted += (_, completed) => ClipCompleted?.Invoke(this, completed);

        var binding = new PlayerBinding
        {
            State = state,
            Player = player,
            Paths = BuildPathCache(clip),
        };

        if (fadeDuration > 0f && _current != null)
        {
            _outgoing = _current;
            _blending = true;
            _blendElapsed = 0f;
            _blendDuration = fadeDuration;
        }
        else
        {
            _outgoing = null;
            _blending = false;
            _blendElapsed = 0f;
            _blendDuration = 0f;
        }
        _current = binding;

        StateChanged?.Invoke(this, GetCurrentAnimatorStateInfo());
    }

    private AnimationClip? ResolveClip(AnimatorState state)
    {
        if (_registeredClips.TryGetValue(state.Name, out var registered))
            return registered;

        if (string.IsNullOrWhiteSpace(state.ClipAsset))
            return null;
        if (_loadedClips.TryGetValue(state.Name, out var loaded))
            return loaded;

        try
        {
            var clip = AssetManager.LoadAsset<AnimationClipAsset>(state.ClipAsset)?.Clip;
            if (clip != null)
                _loadedClips[state.Name] = clip;
            return clip;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AnimatorComponent] Could not load clip asset '{state.ClipAsset}' for state '{state.Name}': {ex.Message}");
            return null;
        }
    }

    private Dictionary<string, Entity> BuildPathCache(AnimationClip clip)
    {
        var cache = new Dictionary<string, Entity>(StringComparer.Ordinal);
        foreach (var track in clip.Tracks)
        {
            if (cache.ContainsKey(track.Path))
                continue;
            var resolved = ResolvePath(track.Path);
            if (resolved != null)
                cache[track.Path] = resolved;
        }
        return cache;
    }

    /// <summary>
    /// Resolves a track path against the owner subtree: <c>""</c> is the owner itself;
    /// otherwise each <c>/</c>-separated segment matches a child by <see cref="Entity.Id"/>
    /// (first match). Returns null when any segment is unresolved.
    /// </summary>
    private Entity? ResolvePath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return Owner;

        Entity? current = Owner;
        foreach (var segment in path.Split('/'))
        {
            if (current == null || string.IsNullOrEmpty(segment))
                return null;
            Entity? next = null;
            foreach (var child in current.Children)
            {
                if (string.Equals(child.Id, segment, StringComparison.Ordinal))
                {
                    next = child;
                    break;
                }
            }
            current = next;
        }
        return current;
    }

    private bool TryTakeTransition()
    {
        if (_current == null)
            return false;

        AnimatorTransition? taken = null;
        foreach (var transition in _controller!.Transitions)
        {
            if (transition.From != _current.State.Name)
                continue;
            if (transition.HasExitTime && _current.Player.NormalizedTime < transition.ExitTime)
                continue;

            bool allHold = true;
            foreach (var condition in transition.Conditions)
            {
                if (!EvaluateCondition(condition))
                {
                    allHold = false;
                    break;
                }
            }
            if (allHold)
            {
                taken = transition;
                break;
            }
        }

        if (taken == null)
            return false;

        // Consume triggers used by the taken transition; they stay set until now.
        foreach (var condition in taken.Conditions)
        {
            if (_controller.Parameters.TryGetValue(condition.Parameter, out var definition)
                && definition.Type == AnimatorParameterType.Trigger)
            {
                _triggers.Remove(condition.Parameter);
            }
        }

        if (!_states.TryGetValue(taken.To, out var target))
            return true;

        EnterState(target, taken.Duration);
        return true;
    }

    private bool EvaluateCondition(AnimatorCondition condition)
    {
        if (_controller == null || !_controller.Parameters.TryGetValue(condition.Parameter, out var definition))
            return false;

        switch (definition.Type)
        {
            case AnimatorParameterType.Bool:
            {
                if (!_boolValues.TryGetValue(definition.Name, out var current))
                    current = definition.BoolValue;
                switch (condition.Operator)
                {
                    case AnimatorConditionOperator.Any:
                        return true;
                    case AnimatorConditionOperator.IsTrue:
                        return current;
                    case AnimatorConditionOperator.IsFalse:
                        return !current;
                    case AnimatorConditionOperator.Equal:
                        return bool.TryParse(condition.Value, out var expected) && current == expected;
                    case AnimatorConditionOperator.NotEqual:
                        return bool.TryParse(condition.Value, out var negated) && current != negated;
                    default:
                        return false;
                }
            }
            case AnimatorParameterType.Int:
            {
                if (!_intValues.TryGetValue(definition.Name, out var current))
                    current = definition.IntValue;
                return Compare(current, condition);
            }
            case AnimatorParameterType.Float:
            {
                if (!_floatValues.TryGetValue(definition.Name, out var current))
                    current = definition.FloatValue;
                return Compare(current, condition);
            }
            case AnimatorParameterType.Trigger:
            {
                bool isSet = _triggers.Contains(definition.Name);
                switch (condition.Operator)
                {
                    case AnimatorConditionOperator.Any:
                    case AnimatorConditionOperator.IsTrue:
                        return isSet;
                    case AnimatorConditionOperator.IsFalse:
                        return !isSet;
                    case AnimatorConditionOperator.Equal:
                        return bool.TryParse(condition.Value, out var expected) && isSet == expected;
                    case AnimatorConditionOperator.NotEqual:
                        return bool.TryParse(condition.Value, out var negated) && isSet != negated;
                    default:
                        return false;
                }
            }
            default:
                return false;
        }
    }

    private static bool Compare<T>(T current, AnimatorCondition condition) where T : IComparable<T>
    {
        switch (condition.Operator)
        {
            case AnimatorConditionOperator.Any:
                return true;
            case AnimatorConditionOperator.IsTrue:
                return current.CompareTo(default!) != 0;
            case AnimatorConditionOperator.IsFalse:
                return current.CompareTo(default!) == 0;
        }

        T expected;
        try
        {
            expected = (T)Convert.ChangeType(condition.Value, typeof(T), CultureInfo.InvariantCulture)!;
        }
        catch (Exception)
        {
            return false;
        }

        int comparison = current.CompareTo(expected);
        return condition.Operator switch
        {
            AnimatorConditionOperator.Equal => comparison == 0,
            AnimatorConditionOperator.NotEqual => comparison != 0,
            AnimatorConditionOperator.Greater => comparison > 0,
            AnimatorConditionOperator.Less => comparison < 0,
            AnimatorConditionOperator.GreaterEqual => comparison >= 0,
            AnimatorConditionOperator.LessEqual => comparison <= 0,
            _ => false,
        };
    }

    private void RequireParameter(string name, AnimatorParameterType expectedType)
    {
        if (_controller == null)
            throw new ArgumentException($"No animator controller is loaded; parameter '{name}' does not exist.", nameof(name));
        if (name == null || !_controller.Parameters.TryGetValue(name, out var definition))
            throw new ArgumentException($"Animator parameter '{name}' does not exist.", nameof(name));
        if (definition.Type != expectedType)
            throw new ArgumentException(
                $"Animator parameter '{name}' is of type '{definition.Type}', not '{expectedType}'.",
                nameof(name));
    }

    private void ApplySamples(IReadOnlyList<TrackSample> samples, Dictionary<string, Entity> paths)
    {
        var gathered = new List<(Entity Entity, float? X, float? Y, float? Rotation, float? ScaleX, float? ScaleY)>();
        var index = new Dictionary<Entity, int>();

        foreach (var sample in samples)
        {
            if (!paths.TryGetValue(sample.Path ?? string.Empty, out var entity))
                continue;

            if (!index.TryGetValue(entity, out int slot))
            {
                slot = gathered.Count;
                index[entity] = slot;
                gathered.Add((entity, null, null, null, null, null));
            }

            var entry = gathered[slot];
            switch (sample.Property)
            {
                case "localPosition.x":
                    entry.X = sample.Value;
                    break;
                case "localPosition.y":
                    entry.Y = sample.Value;
                    break;
                case "localRotation":
                    entry.Rotation = sample.Value;
                    break;
                case "localScale.x":
                    entry.ScaleX = sample.Value;
                    break;
                case "localScale.y":
                    entry.ScaleY = sample.Value;
                    break;
                default:
                    continue;
            }
            gathered[slot] = entry;
        }

        foreach (var entry in gathered)
        {
            if (entry.X.HasValue || entry.Y.HasValue)
            {
                Vector2 basePosition = entry.Entity.Parent != null ? entry.Entity.LocalPosition : entry.Entity.Position;
                entry.Entity.SetLocalPosition(new Vector2(entry.X ?? basePosition.X, entry.Y ?? basePosition.Y));
            }
            if (entry.Rotation.HasValue)
                entry.Entity.SetLocalRotation(entry.Rotation.Value);
            if (entry.ScaleX.HasValue || entry.ScaleY.HasValue)
            {
                entry.Entity.Scale = new Vector2(entry.ScaleX ?? entry.Entity.Scale.X, entry.ScaleY ?? entry.Entity.Scale.Y);
            }
        }
    }

    private void ApplyBlended(
        IReadOnlyList<TrackSample> outgoing,
        IReadOnlyList<TrackSample> incoming,
        float t,
        Dictionary<string, Entity> outgoingPaths,
        Dictionary<string, Entity> incomingPaths)
    {
        var merged = new Dictionary<(string Path, string Property), TrackSample>();

        foreach (var sample in outgoing)
        {
            merged[(sample.Path ?? string.Empty, sample.Property)] =
                new TrackSample { Path = sample.Path ?? string.Empty, Property = sample.Property, Value = sample.Value };
        }

        foreach (var sample in incoming)
        {
            var key = (Path: sample.Path ?? string.Empty, Property: sample.Property);
            if (merged.TryGetValue(key, out var prior))
            {
                float blended = string.Equals(sample.Property, "localRotation", StringComparison.Ordinal)
                    ? LerpAngle(prior.Value, sample.Value, t)
                    : prior.Value * (1f - t) + sample.Value * t;
                merged[key] = new TrackSample { Path = key.Path, Property = key.Property, Value = blended };
            }
            else
            {
                merged[key] = new TrackSample { Path = key.Path, Property = key.Property, Value = sample.Value };
            }
        }

        var paths = new Dictionary<string, Entity>(outgoingPaths, StringComparer.Ordinal);
        foreach (var (path, entity) in incomingPaths)
            paths[path] = entity;
        ApplySamples(new List<TrackSample>(merged.Values), paths);
    }

    private static float LerpAngle(float from, float to, float t)
    {
        float delta = to - from;
        while (delta > (float)Math.PI)
            delta -= 2f * (float)Math.PI;
        while (delta <= -(float)Math.PI)
            delta += 2f * (float)Math.PI;
        return from + delta * t;
    }
}
