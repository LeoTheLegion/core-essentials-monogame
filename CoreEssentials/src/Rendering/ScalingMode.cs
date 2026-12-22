namespace CoreEssentials.Rendering;

/// <summary>How the logical render target is scaled to fit the window.</summary>
public enum ScalingMode
{
    /// <summary>Largest fractional scale that fits, preserving aspect ratio.</summary>
    Fit,

    /// <summary>Largest whole-number scale that fits; falls back to <see cref="Fit"/> when the window is smaller than the logical size.</summary>
    Integer
}
