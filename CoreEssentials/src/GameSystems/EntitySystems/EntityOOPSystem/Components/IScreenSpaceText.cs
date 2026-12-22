namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components;

/// <summary>
/// Marks a text component that draws in the screen-space GUI pass (native window
/// resolution) instead of the world pass, when <see cref="IsScreenSpace"/> is true.
/// </summary>
public interface IScreenSpaceText
{
    /// <summary>When true, the component draws in the screen-space GUI pass.</summary>
    bool IsScreenSpace { get; }

    /// <summary>Window pixels per logical pixel for the current UI transform; 1 when unknown.</summary>
    float UiScale { get; set; }
}
