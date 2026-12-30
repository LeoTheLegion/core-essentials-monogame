namespace CoreEssentials.Assets;

/// <summary>
/// A named event fired when playback crosses <see cref="Time"/> in an
/// <see cref="AnimationClip"/>. This is data only: consumers dispatch on
/// <see cref="FunctionName"/>, no method is resolved by reflection.
/// </summary>
public class AnimationEvent
{
    /// <summary>Gets or sets the time of the event, in seconds from the start of the clip.</summary>
    public float Time { get; set; }

    /// <summary>Gets or sets the name of the event the consumer dispatches on.</summary>
    public string FunctionName { get; set; } = string.Empty;

    /// <summary>Gets or sets the float parameter carried by the event.</summary>
    public float FloatParameter { get; set; }

    /// <summary>Gets whether <see cref="FloatParameter"/> was set explicitly.</summary>
    public bool HasFloatParameter { get; set; }

    /// <summary>Gets or sets the int parameter carried by the event.</summary>
    public int IntParameter { get; set; }

    /// <summary>Gets whether <see cref="IntParameter"/> was set explicitly.</summary>
    public bool HasIntParameter { get; set; }

    /// <summary>Gets or sets the string parameter carried by the event.</summary>
    public string StringParameter { get; set; } = string.Empty;

    /// <summary>Gets whether <see cref="StringParameter"/> was set explicitly.</summary>
    public bool HasStringParameter { get; set; }

    /// <summary>Initializes a new instance of the <see cref="AnimationEvent"/> class.</summary>
    public AnimationEvent()
    {
    }
}
