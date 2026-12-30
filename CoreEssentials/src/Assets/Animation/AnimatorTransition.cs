using System;
using System.Collections.Generic;

namespace CoreEssentials.Assets;

/// <summary>
/// A transition from one <see cref="AnimatorState"/> to another. Taken when every
/// <see cref="Conditions"/> entry holds and, when <see cref="HasExitTime"/> is set, the
/// current clip's normalized time has reached <see cref="ExitTime"/>.
/// </summary>
public class AnimatorTransition
{
    /// <summary>Gets the name of the state this transition leaves.</summary>
    public string From { get; }

    /// <summary>Gets the name of the state this transition enters.</summary>
    public string To { get; }

    /// <summary>Gets whether <see cref="ExitTime"/> gates this transition.</summary>
    public bool HasExitTime { get; }

    /// <summary>Gets the normalized time (0 to 1) the current clip must reach before this transition can fire.</summary>
    public float ExitTime { get; }

    /// <summary>Gets the crossfade duration in seconds; 0 switches immediately.</summary>
    public float Duration { get; }

    /// <summary>Gets the conditions that must all hold for this transition, in declaration order.</summary>
    public IReadOnlyList<AnimatorCondition> Conditions { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimatorTransition"/> class.
    /// </summary>
    /// <param name="from">The state name this transition leaves.</param>
    /// <param name="to">The state name this transition enters.</param>
    /// <param name="conditions">The conditions that must all hold.</param>
    /// <param name="hasExitTime">Whether <paramref name="exitTime"/> gates this transition.</param>
    /// <param name="exitTime">The normalized time gating this transition (default 0.9).</param>
    /// <param name="duration">The crossfade duration in seconds (default 0, immediate).</param>
    public AnimatorTransition(
        string from,
        string to,
        IEnumerable<AnimatorCondition>? conditions = null,
        bool hasExitTime = false,
        float exitTime = 0.9f,
        float duration = 0f)
    {
        if (string.IsNullOrWhiteSpace(from))
            throw new ArgumentException("Transition 'From' state cannot be null or empty.", nameof(from));
        if (string.IsNullOrWhiteSpace(to))
            throw new ArgumentException("Transition 'To' state cannot be null or empty.", nameof(to));

        From = from;
        To = to;
        HasExitTime = hasExitTime;
        ExitTime = exitTime;
        Duration = duration;
        var list = new List<AnimatorCondition>();
        if (conditions != null)
        {
            foreach (var condition in conditions)
            {
                if (condition == null)
                    throw new ArgumentNullException(nameof(conditions), "Transition conditions cannot contain null entries.");
                list.Add(condition);
            }
        }
        Conditions = list;
    }
}
