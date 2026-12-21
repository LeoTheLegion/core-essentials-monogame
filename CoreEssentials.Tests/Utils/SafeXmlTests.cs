using System;
using System.Xml;
using System.Xml.Serialization;
using CoreEssentials.Utils;
using Xunit;

namespace CoreEssentials.Tests.Utils;

public class SafeXmlTests
{
    [Fact]
    public void Parse_ValidXml_ReturnsDocument()
    {
        var doc = SafeXml.Parse("<Root><Child>value</Child></Root>");

        Assert.Equal("Root", doc.Root?.Name.LocalName);
        Assert.Equal("value", doc.Root?.Element("Child")?.Value);
    }

    [Fact]
    public void Parse_InternalEntityExpansion_Throws()
    {
        const string xml = """
            <?xml version="1.0"?>
            <!DOCTYPE Root [<!ENTITY lol "lol">]>
            <Root>&lol;</Root>
            """;

        Assert.Throws<XmlException>(() => SafeXml.Parse(xml));
    }

    [Fact]
    public void Parse_ExternalEntity_Throws()
    {
        const string xml = """
            <?xml version="1.0"?>
            <!DOCTYPE Root [<!ENTITY xxe SYSTEM "file:///etc/passwd">]>
            <Root>&xxe;</Root>
            """;

        Assert.Throws<XmlException>(() => SafeXml.Parse(xml));
    }

    [Fact]
    public void Parse_MalformedXml_Throws()
    {
        Assert.Throws<XmlException>(() => SafeXml.Parse("<Root><Unclosed></Root>"));
    }

    [Fact]
    public void Deserialize_DtdPayload_Throws()
    {
        var serializer = new XmlSerializer(typeof(SimpleDto), "urn:test");
        const string xml = """
            <?xml version="1.0"?>
            <!DOCTYPE SimpleDto [<!ENTITY xxe SYSTEM "file:///etc/passwd">]>
            <SimpleDto xmlns="urn:test"><Name>&xxe;</Name></SimpleDto>
            """;

        // XmlSerializer wraps reader failures in InvalidOperationException,
        // but the DTD rejection itself must surface as an XmlException inside.
        var ex = Assert.Throws<InvalidOperationException>(() => SafeXml.Deserialize(serializer, xml));
        Assert.IsAssignableFrom<XmlException>(ex.InnerException);
    }

    [Fact]
    public void Deserialize_ValidXml_ReturnsObject()
    {
        var serializer = new XmlSerializer(typeof(SimpleDto), "urn:test");
        var result = SafeXml.Deserialize(serializer,
            "<SimpleDto xmlns=\"urn:test\"><Name>hello</Name></SimpleDto>");

        Assert.IsType<SimpleDto>(result);
        Assert.Equal("hello", ((SimpleDto)result).Name);
    }

    [XmlRoot("SimpleDto", Namespace = "urn:test")]
    public sealed class SimpleDto
    {
        [XmlElement("Name")]
        public string? Name { get; set; }
    }
}
