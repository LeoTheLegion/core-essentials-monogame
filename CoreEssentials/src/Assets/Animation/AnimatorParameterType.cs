namespace CoreEssentials.Assets;

/// <summary>The type of an <see cref="AnimatorParameter"/>.</summary>
public enum AnimatorParameterType
{
    /// <summary>A boolean parameter, set with <c>SetBool</c>.</summary>
    Bool,

    /// <summary>An integer parameter, set with <c>SetInteger</c>.</summary>
    Int,

    /// <summary>A floating-point parameter, set with <c>SetFloat</c>.</summary>
    Float,

    /// <summary>A trigger parameter, set with <c>SetTrigger</c> and consumed by transitions.</summary>
    Trigger,
}
