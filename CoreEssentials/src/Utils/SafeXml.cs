using System;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace CoreEssentials.Utils;

/// <summary>
/// DTD-safe XML parsing for untrusted game data (asset XML, scene/prefab/save files).
/// Every parser in the library must go through here so XXE / entity-expansion
/// payloads cannot resolve external entities or expand internal entities.
/// </summary>
internal static class SafeXml
{
    /// <summary>Returns reader settings that reject DTDs outright.</summary>
    public static XmlReaderSettings DtdFreeSettings => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
    };

    /// <summary>Parses an XML string with DTDs prohibited.</summary>
    /// <exception cref="System.Xml.XmlException">Thrown when the XML is malformed or contains a DTD.</exception>
    public static XDocument Parse(string xmlData)
    {
        using var reader = XmlReader.Create(new StringReader(xmlData), DtdFreeSettings);
        return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }

    /// <summary>Deserializes <paramref name="xmlContent"/> with DTDs prohibited.</summary>
    /// <exception cref="System.Xml.XmlException">Thrown when the XML is malformed or contains a DTD.</exception>
    public static object? Deserialize(XmlSerializer serializer, string xmlContent)
    {
        using var reader = XmlReader.Create(new StringReader(xmlContent), DtdFreeSettings);
        return serializer.Deserialize(reader);
    }

    /// <summary>
    /// Deserializes <paramref name="xmlContent"/> trying each namespace in order, with DTDs
    /// prohibited. Accepts legacy <c>http://</c> documents alongside the canonical
    /// <c>https://</c> ones for the CoreEssentials asset namespaces.
    /// </summary>
    /// <exception cref="System.Xml.XmlException">Thrown when no namespace matches or the XML is malformed.</exception>
    public static object? DeserializeWithNamespaces(Type type, string xmlContent, params string[] namespaces)
    {
        Exception? lastError = null;
        foreach (var ns in namespaces)
        {
            try
            {
                // XmlSerializer(type, ns) is ignored when the type carries an
                // [XmlRoot(Namespace = ...)] attribute, so override the root
                // namespace per attempt instead.
                var existing = type.GetCustomAttributes(typeof(XmlRootAttribute), false).FirstOrDefault() as XmlRootAttribute;
                var overrides = new XmlAttributeOverrides();
                overrides.Add(type, new XmlAttributes
                {
                    XmlRoot = new XmlRootAttribute
                    {
                        ElementName = existing?.ElementName ?? type.Name,
                        Namespace = ns,
                        IsNullable = existing?.IsNullable ?? false,
                    }
                });
                return Deserialize(new XmlSerializer(type, overrides), xmlContent);
            }
            catch (Exception ex)
            {
                lastError = ex;
            }
        }
        throw lastError ?? new InvalidOperationException("No XML namespaces were provided.");
    }
}
