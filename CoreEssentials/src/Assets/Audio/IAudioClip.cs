using CoreEssentials.Audio;

namespace CoreEssentials.Assets;

/// <summary>
/// Defines the contract for audio clip assets.
/// </summary>
public interface IAudioClip
{
    /// <summary>Gets the underlying sound effect.</summary>
    /// <summary>Gets the underlying sound effect, or null if unloaded.</summary>
    ISoundEffect? SoundEffect { get; }
    /// <summary>Gets the volume level (0.0 to 1.0).</summary>
    float Volume { get; }
    /// <summary>Indicates whether the clip should loop.</summary>
    bool Loop { get; set; }
    /// <summary>The name of the asset.</summary>
    string Name { get; }
}
