namespace CoreEssentials.Assets;

/// <summary>The sampled value of one <see cref="AnimationTrack"/> at one instant.</summary>
public struct TrackSample
{
    /// <summary>Gets or sets the relative path of the bound entity.</summary>
    public string Path { get; set; }

    /// <summary>Gets or sets the bound property.</summary>
    public string Property { get; set; }

    /// <summary>Gets or sets the sampled value.</summary>
    public float Value { get; set; }
}
