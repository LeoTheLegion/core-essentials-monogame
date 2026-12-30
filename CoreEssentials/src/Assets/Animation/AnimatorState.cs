using System;

namespace CoreEssentials.Assets;

/// <summary>
/// One state of an <see cref="AnimatorControllerAsset"/>: a named clip binding with optional
/// playback overrides. A null <see cref="Looping"/> or <see cref="Speed"/> leaves the clip's
/// own wrap mode / the default speed of 1 in effect.
/// </summary>
public class AnimatorState
{
    /// <summary>Gets the state name.</summary>
    public string Name { get; }

    /// <summary>Gets the <see cref="AnimationClipAsset"/> path backing this state (e.g. "Animations/idle.xml").</summary>
    public string ClipAsset { get; }

    /// <summary>Gets the looping override, or null to use the clip's wrap mode.</summary>
    public bool? Looping { get; }

    /// <summary>Gets the speed override, or null to play at speed 1.</summary>
    public float? Speed { get; }

    /// <summary>Gets whether this is the default state entered on attach.</summary>
    public bool IsDefault { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimatorState"/> class.
    /// </summary>
    /// <param name="name">The state name; cannot be null or empty.</param>
    /// <param name="clipAsset">The <see cref="AnimationClipAsset"/> path backing this state.</param>
    /// <param name="looping">Looping override, or null to use the clip's wrap mode.</param>
    /// <param name="speed">Speed override, or null for speed 1.</param>
    /// <param name="isDefault">Whether this is the default state.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or empty.</exception>
    public AnimatorState(
        string name,
        string clipAsset,
        bool? looping = null,
        float? speed = null,
        bool isDefault = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("State name cannot be null or empty.", nameof(name));

        Name = name;
        ClipAsset = clipAsset ?? string.Empty;
        Looping = looping;
        Speed = speed;
        IsDefault = isDefault;
    }
}
