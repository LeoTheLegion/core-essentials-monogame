using System;
using System.Collections.Generic;

namespace CoreEssentials.Assets;

/// <summary>
/// One property curve in an <see cref="AnimationClip"/>, bound to a descendant by
/// <see cref="Path"/> (<c>""</c> is the animated entity itself) and to a single
/// float property by <see cref="Property"/>.
/// </summary>
public class AnimationTrack
{
    /// <summary>The property names a track may bind to.</summary>
    public static IReadOnlyList<string> SupportedProperties { get; } = new[]
    {
        "localPosition.x",
        "localPosition.y",
        "localRotation",
        "localScale.x",
        "localScale.y",
    };

    /// <summary>Gets the relative path of the bound entity (<c>""</c> is the owner itself).</summary>
    public string Path { get; }

    /// <summary>Gets the bound property (one of <see cref="SupportedProperties"/>).</summary>
    public string Property { get; }

    /// <summary>Gets the curve driving the bound property.</summary>
    public AnimationCurve Curve { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimationTrack"/> class.
    /// </summary>
    /// <param name="path">The relative path of the bound entity; <c>""</c> is the owner itself.</param>
    /// <param name="property">The bound property; must be one of <see cref="SupportedProperties"/>.</param>
    /// <param name="curve">The curve driving the property.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="path"/>, <paramref name="property"/> or <paramref name="curve"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="property"/> is empty or not a supported property.</exception>
    public AnimationTrack(string path, string property, AnimationCurve curve)
    {
        Path = path ?? throw new ArgumentNullException(nameof(path));
        if (string.IsNullOrWhiteSpace(property))
            throw new ArgumentException("Track property cannot be null or empty.", nameof(property));
        if (!SupportedProperties.Contains(property))
            throw new ArgumentException(
                $"Unknown animation property '{property}'. Supported properties: {string.Join(", ", SupportedProperties)}.",
                nameof(property));
        Property = property;
        Curve = curve ?? throw new ArgumentNullException(nameof(curve));
    }
}
