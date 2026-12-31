using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using CoreEssentials.Utils;

namespace CoreEssentials.Assets;

/// <summary>
/// Represents an asset containing XML configuration data for game resources.
/// </summary>
public class XMLAsset : Asset
{
    // Allow the content to be cleared by setting this field to null.
    private string? _xmlContent;

    /// <summary>
    /// Gets the raw XML content of this asset.
    /// </summary>
    /// <summary>Gets the raw XML content of this asset, or null if unloaded.</summary>
    public string? XMLContent => _xmlContent;

    /// <summary>
    /// Initializes a new instance of the XMLAsset class with the specified name.
    /// </summary>
    /// <param name="name">The name/identifier for this asset.</param>
    public XMLAsset(string name) : base(name)
    {
    }

    /// <summary>
    /// Loads the XML content from file into this asset instance.
    /// </summary>
    /// <param name="contentManager">The content manager used to locate and load assets.</param>
    public override void Load(IContentManager contentManager)
    {
        if (contentManager == null)
        {
            throw new ArgumentNullException(nameof(contentManager), "Content manager cannot be null.");
        }

        var exePath = AppContext.BaseDirectory;
        var contentRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(exePath, "Content"));
        var filePath = GetContentFilePath(contentRoot, _assetName);

        _xmlContent = ResolveInheritance(filePath, contentRoot, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Resolves the file for <paramref name="assetName"/> under <paramref name="contentRoot"/>,
    /// rejecting rooted names and paths that escape the Content directory.
    /// </summary>
    private static string GetContentFilePath(string contentRoot, string assetName)
    {
        var filePath = Path.GetFullPath(Path.Combine(contentRoot, assetName));
        if (!filePath.StartsWith(contentRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Asset name '{assetName}' resolves outside the Content directory.", nameof(assetName));
        return filePath;
    }

    /// <summary>
    /// Reads an XML asset, following a root <c>Base</c> attribute to a same-type base asset.
    /// The base is resolved relative to the inheriting asset's directory (an explicit
    /// <c>Content/</c>-relative path also works), fully resolved first so chains inherit
    /// transitively, then merged: derived attributes win, a leaf child replaces a base
    /// leaf of the same name, containers merge recursively, and new children append.
    /// Assets without a <c>Base</c> attribute are returned exactly as written.
    /// </summary>
    private static string ResolveInheritance(string filePath, string contentRoot, HashSet<string> chain)
    {
        if (!chain.Add(filePath))
            throw new InvalidOperationException($"XML asset inheritance cycle detected at '{filePath}'.");

        var raw = File.ReadAllText(filePath);
        var root = SafeXml.Parse(raw).Root
            ?? throw new InvalidOperationException($"XML asset '{filePath}' has no root element.");

        var baseValue = root.Attribute("Base")?.Value;
        if (string.IsNullOrWhiteSpace(baseValue))
            return raw;

        var baseAssetName = Path.IsPathRooted(baseValue)
            ? baseValue
            : Path.Combine(Path.GetDirectoryName(Path.GetRelativePath(contentRoot, filePath)) ?? string.Empty, baseValue);
        var baseFilePath = GetContentFilePath(contentRoot, baseAssetName);
        var baseRoot = SafeXml.Parse(ResolveInheritance(baseFilePath, contentRoot, chain)).Root
            ?? throw new InvalidOperationException($"XML asset '{baseFilePath}' has no root element.");

        if (baseRoot.Name != root.Name)
            throw new InvalidOperationException(
                $"XML asset '{filePath}' cannot inherit from '{baseFilePath}': root element '{root.Name.LocalName}' " +
                $"does not match base root '{baseRoot.Name.LocalName}'.");

        return new XDocument(MergeElement(baseRoot, root, isRoot: true)).ToString();
    }

    /// <summary>
    /// Merges <paramref name="derived"/> over a deep copy of <paramref name="baseElement"/>,
    /// recursing into containers present on both sides.
    /// </summary>
    private static XElement MergeElement(XElement baseElement, XElement derived, bool isRoot)
    {
        var merged = new XElement(baseElement);

        foreach (var attribute in derived.Attributes())
        {
            if (attribute.IsNamespaceDeclaration)
                continue;
            if (isRoot && attribute.Name.LocalName == "Base" && attribute.Name.NamespaceName.Length == 0)
                continue;
            merged.SetAttributeValue(attribute.Name, attribute.Value);
        }

        foreach (var derivedChild in derived.Elements())
        {
            var existing = FindExistingChild(merged, derivedChild);
            if (existing == null)
            {
                merged.Add(new XElement(derivedChild));
                continue;
            }

            if (!derivedChild.Elements().Any() || !existing.Elements().Any())
                existing.ReplaceWith(new XElement(derivedChild));
            else
                MergeInto(existing, derivedChild);
        }

        return merged;
    }

    /// <summary>
    /// Merges derived children into an existing base container, in place so sibling
    /// order (and therefore base child positions) is preserved.
    /// </summary>
    private static void MergeInto(XElement baseContainer, XElement derivedContainer)
    {
        foreach (var attribute in derivedContainer.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration)
                baseContainer.SetAttributeValue(attribute.Name, attribute.Value);
        }

        foreach (var derivedChild in derivedContainer.Elements())
        {
            var existing = FindExistingChild(baseContainer, derivedChild);
            if (existing == null)
            {
                baseContainer.Add(new XElement(derivedChild));
                continue;
            }

            if (!derivedChild.Elements().Any() || !existing.Elements().Any())
                existing.ReplaceWith(new XElement(derivedChild));
            else
                MergeInto(existing, derivedChild);
        }
    }

    /// <summary>
    /// Finds the base child a derived child overrides: same element name plus the same
    /// key attribute where one exists (<c>Name</c> for properties/tags, <c>Type</c> for
    /// components), falling back to the first element with the same name.
    /// </summary>
    private static XElement? FindExistingChild(XElement container, XElement derivedChild)
    {
        var keyAttr = derivedChild.Attribute("Name") ?? derivedChild.Attribute("Type");
        if (keyAttr != null)
        {
            var keyed = container.Elements(derivedChild.Name)
                .FirstOrDefault(c => c.Attribute(keyAttr.Name)?.Value == keyAttr.Value);
            if (keyed != null)
                return keyed;
        }

        return container.Elements(derivedChild.Name).FirstOrDefault();
    }

    /// <summary>
    /// Unloads the XML asset and clears its cached content.
    /// </summary>
    /// <param name="contentManager">The content manager used for unloading.</param>
    public override void Unload(IContentManager contentManager)
    {
        if (contentManager == null)
        {
            throw new ArgumentNullException(nameof(contentManager), "Content manager cannot be null.");
        }
        // Reset the XML content to an empty string instead of null.
        // This satisfies the non‑nullable reference type for `_xmlContent`.
        _xmlContent = null;
    }
}
