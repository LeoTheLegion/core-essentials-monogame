namespace CoreEssentials.Assets;

/// <summary>The comparison an <see cref="AnimatorCondition"/> applies between a parameter and its value.</summary>
public enum AnimatorConditionOperator
{
    /// <summary>Parameter equals the condition value (==).</summary>
    Equal,

    /// <summary>Parameter does not equal the condition value (!=).</summary>
    NotEqual,

    /// <summary>Parameter is greater than the condition value (&gt;).</summary>
    Greater,

    /// <summary>Parameter is less than the condition value (&lt;).</summary>
    Less,

    /// <summary>Parameter is greater than or equal to the condition value (&gt;=).</summary>
    GreaterEqual,

    /// <summary>Parameter is less than or equal to the condition value (&lt;=).</summary>
    LessEqual,

    /// <summary>Boolean parameter is true (or a numeric parameter is non-zero).</summary>
    IsTrue,

    /// <summary>Boolean parameter is false (or a numeric parameter is zero).</summary>
    IsFalse,

    /// <summary>The condition is always satisfied, regardless of the parameter value.</summary>
    Any,
}
