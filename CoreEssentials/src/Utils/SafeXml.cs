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
}
