using System;

namespace CoreEssentials.Assets;

/// <summary>
/// A named state-machine parameter with a typed default value. The typed defaults matching
/// <see cref="Type"/> are populated (<see cref="BoolValue"/>, <see cref="IntValue"/> or
/// <see cref="FloatValue"/>); triggers have no default value.
/// </summary>
public class AnimatorParameter
{
    /// <summary>Gets the parameter name.</summary>
    public string Name { get; }

    /// <summary>Gets the parameter type.</summary>
    public AnimatorParameterType Type { get; }

    /// <summary>Gets the default value for a <see cref="AnimatorParameterType.Bool"/> parameter.</summary>
    public bool BoolValue { get; }

    /// <summary>Gets the default value for a <see cref="AnimatorParameterType.Int"/> parameter.</summary>
    public int IntValue { get; }

    /// <summary>Gets the default value for a <see cref="AnimatorParameterType.Float"/> parameter.</summary>
    public float FloatValue { get; }

    /// <summary>Gets whether a trigger is in its default (unset) state. Always false.</summary>
    public bool TriggerIsDefault => false;

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimatorParameter"/> class.
    /// </summary>
    /// <param name="name">The parameter name; cannot be null or empty.</param>
    /// <param name="type">The parameter type.</param>
    /// <param name="boolValue">Default value for a <see cref="AnimatorParameterType.Bool"/> parameter.</param>
    /// <param name="intValue">Default value for a <see cref="AnimatorParameterType.Int"/> parameter.</param>
    /// <param name="floatValue">Default value for a <see cref="AnimatorParameterType.Float"/> parameter.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or empty, or <paramref name="type"/> is not a defined value.</exception>
    public AnimatorParameter(
        string name,
        AnimatorParameterType type,
        bool boolValue = false,
        int intValue = 0,
        float floatValue = 0f)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Parameter name cannot be null or empty.", nameof(name));
        if (!Enum.IsDefined(typeof(AnimatorParameterType), type))
            throw new ArgumentException($"Unknown animator parameter type value '{type}'.", nameof(type));

        Name = name;
        Type = type;
        BoolValue = boolValue;
        IntValue = intValue;
        FloatValue = floatValue;
    }
}
