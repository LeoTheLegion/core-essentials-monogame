using System;

namespace CoreEssentials.Assets;

/// <summary>
/// One condition on an <see cref="AnimatorTransition"/>: a parameter compared against
/// <see cref="Value"/> parsed according to the parameter's type at evaluation time.
/// </summary>
public class AnimatorCondition
{
    /// <summary>Gets the name of the parameter this condition reads.</summary>
    public string Parameter { get; }

    /// <summary>Gets the comparison applied between the parameter value and <see cref="Value"/>.</summary>
    public AnimatorConditionOperator Operator { get; }

    /// <summary>Gets the condition value as written in XML; parsed per parameter type when evaluated.</summary>
    public string Value { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimatorCondition"/> class.
    /// </summary>
    /// <param name="parameter">The parameter name; cannot be null or empty.</param>
    /// <param name="operator">The comparison operator.</param>
    /// <param name="value">The condition value, parsed per parameter type at evaluation.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="parameter"/> is null or empty, or <paramref name="operator"/> is not a defined value.</exception>
    public AnimatorCondition(string parameter, AnimatorConditionOperator @operator, string value = "")
    {
        if (string.IsNullOrWhiteSpace(parameter))
            throw new ArgumentException("Condition parameter cannot be null or empty.", nameof(parameter));
        if (!Enum.IsDefined(typeof(AnimatorConditionOperator), @operator))
            throw new ArgumentException($"Unknown animator condition operator value '{@operator}'.", nameof(@operator));

        Parameter = parameter;
        Operator = @operator;
        Value = value ?? string.Empty;
    }
}
