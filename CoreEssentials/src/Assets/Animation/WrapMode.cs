namespace CoreEssentials.Assets;

/// <summary>How a <see cref="AnimationCurve"/> behaves outside its keyed range.</summary>
public enum WrapMode
{
    /// <summary>Clamp to the first or last key value outside the keyed range.</summary>
    Once,

    /// <summary>Repeat the keyed range from its start when time passes the last key.</summary>
    Loop,

    /// <summary>Play the keyed range forward, then backward, repeating.</summary>
    PingPong,

    /// <summary>Clamp to the first or last key value outside the keyed range, forever.</summary>
    ClampForever,
}
