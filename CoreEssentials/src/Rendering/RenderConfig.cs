using System;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using CoreEssentials.Assets;
using CoreEssentials.Utils;
using Microsoft.Xna.Framework;

namespace CoreEssentials.Rendering;

/// <summary>
/// Loads the render-resolution configuration from an XML file, following the
/// <c>PhysicsConfig</c> pattern. Example XML:
/// <code>
/// &lt;RenderConfig&gt;
///     &lt;RenderResolution width="1280" height="720" /&gt;
///     &lt;ScalingMode&gt;Fit&lt;/ScalingMode&gt;
/// &lt;/RenderConfig&gt;
/// </code>
/// </summary>
public sealed class RenderConfig
{
    /// <summary>Gets the logical render resolution.</summary>
    public Point RenderResolution { get; }

    /// <summary>Gets how the logical target is scaled to fit the window.</summary>
    public ScalingMode ScalingMode { get; }

    private RenderConfig(Point renderResolution, ScalingMode scalingMode)
    {
        RenderResolution = renderResolution;
        ScalingMode = scalingMode;
    }

    /// <summary>Creates a config with the code defaults (1280x720, Fit).</summary>
    public static RenderConfig CreateDefault() => new(new Point(1280, 720), ScalingMode.Fit);

    /// <summary>Loads a config from an XML asset (resolved through the <see cref="AssetManager"/>).</summary>
    public static RenderConfig LoadFromAsset(string assetName)
    {
        var xmlAsset = AssetManager.LoadAsset<XMLAsset>(assetName);
        if (xmlAsset.XMLContent == null)
            throw new InvalidOperationException($"Render config asset '{assetName}' has no content loaded.");

        return LoadFromXml(xmlAsset.XMLContent);
    }

    /// <summary>Parses a config from an XML string. Expects a root element named <c>RenderConfig</c>.</summary>
    /// <exception cref="FormatException">Thrown when the root element is missing/misnamed or a value is invalid.</exception>
    public static RenderConfig LoadFromXml(string xmlData)
    {
        if (string.IsNullOrWhiteSpace(xmlData))
            throw new FormatException("Render config XML is empty.");

        var root = SafeXml.Parse(xmlData).Root
            ?? throw new FormatException("Render config XML is empty.");
        if (!string.Equals(root.Name.LocalName, "RenderConfig", StringComparison.OrdinalIgnoreCase))
            throw new FormatException("Root element must be 'RenderConfig'.");

        var resolutionElement = FindChild(root, "RenderResolution");
        var width = ParseInt(resolutionElement, "width", 1280);
        var height = ParseInt(resolutionElement, "height", 720);
        if (width <= 0 || height <= 0)
            throw new FormatException("RenderResolution width and height must be positive.");

        var modeText = FindChild(root, "ScalingMode")?.Value.Trim();
        var mode = ScalingMode.Fit;
        if (!string.IsNullOrEmpty(modeText) && !Enum.TryParse(modeText, ignoreCase: true, out mode))
            throw new FormatException($"Unknown ScalingMode '{modeText}'. Expected 'Fit' or 'Integer'.");

        return new RenderConfig(new Point(width, height), mode);
    }

    private static XElement? FindChild(XElement parent, string localName)
        => parent.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, localName, StringComparison.OrdinalIgnoreCase));

    private static int ParseInt(XElement? element, string attributeName, int fallback)
        => int.TryParse(element?.Attribute(attributeName)?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value : fallback;
}
