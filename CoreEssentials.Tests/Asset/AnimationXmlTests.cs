using System;
using System.Xml.Serialization;
using CoreEssentials.Assets;
using CoreEssentials.Utils;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace CoreEssentials.Tests.Asset;

/// <summary>
/// Tests for the XML shapes of <see cref="TransformClipAsset"/> and
/// <see cref="AnimationSetAsset"/>. Parsing goes through <see cref="SafeXml"/> directly
/// (the same path the assets use), so no graphics device or AssetManager is needed.
/// </summary>
public class AnimationXmlTests
{
    private const string ClipNamespace = "https://schemas.coreessentials.monogame/2025/transformclip";
    private const string SetNamespace = "https://schemas.coreessentials.monogame/2025/animation";

    private static T Deserialize<T>(string xml, string ns, string rootElement) where T : class
    {
        var overrides = new XmlAttributeOverrides();
        overrides.Add(typeof(T), new XmlAttributes
        {
            XmlRoot = new XmlRootAttribute { ElementName = rootElement, Namespace = ns }
        });
        return (T)SafeXml.Deserialize(new XmlSerializer(typeof(T), overrides), xml)!;
    }

    [Fact]
    public void TransformClipXml_ParsesAllChannels()
    {
        var xml = $"""
            <TransformClipData xmlns="{ClipNamespace}">
              <Keyframe>
                <Time>0</Time>
                <Position><X>10</X><Y>20</Y></Position>
                <Rotation>0.5</Rotation>
                <Scale><X>1</X><Y>2</Y></Scale>
              </Keyframe>
              <Keyframe>
                <Time>0.25</Time>
                <Position><X>30</X><Y>40</Y></Position>
              </Keyframe>
            </TransformClipData>
            """;

        var data = Deserialize<TransformClipAsset.TransformClipDataXml>(xml, ClipNamespace, "TransformClipData");

        Assert.Equal(2, data.Keyframes!.Count);
        Assert.Equal(0f, data.Keyframes[0].Time);
        Assert.Equal(10f, data.Keyframes[0].Position!.X);
        Assert.Equal(20f, data.Keyframes[0].Position.Y);
        Assert.Equal(0.5f, data.Keyframes[0].Rotation!.Value);
        Assert.Equal(2f, data.Keyframes[0].Scale!.Y);
        Assert.Null(data.Keyframes[1].Rotation);
        Assert.Null(data.Keyframes[1].Scale);
    }

    [Fact]
    public void TransformClipXml_LegacyHttpNamespace_Parses()
    {
        var xml = """
            <TransformClipData xmlns="http://schemas.coreessentials.monogame/2025/transformclip">
              <Keyframe><Time>0</Time><Rotation>1</Rotation></Keyframe>
            </TransformClipData>
            """;

        var data = SafeXml.DeserializeWithNamespaces(
            typeof(TransformClipAsset.TransformClipDataXml), xml,
            ClipNamespace, "http://schemas.coreessentials.monogame/2025/transformclip")
            as TransformClipAsset.TransformClipDataXml;

        Assert.NotNull(data);
        Assert.Single(data!.Keyframes!);
        Assert.Equal(1f, data.Keyframes[0].Rotation!.Value);
    }

    [Fact]
    public void AnimationSetXml_ParsesEntriesWithDefaults()
    {
        var xml = $"""
            <AnimationSetData xmlns="{SetNamespace}">
              <Animation>
                <Name>idle</Name>
                <Sprite>Sprites/idle.xml</Sprite>
              </Animation>
              <Animation>
                <Name>walk</Name>
                <Sprite>Sprites/walk.xml</Sprite>
                <Looping>false</Looping>
                <Speed>1.5</Speed>
                <Flip>horizontal</Flip>
              </Animation>
            </AnimationSetData>
            """;

        var data = Deserialize<AnimationSetAsset.AnimationSetDataXml>(xml, SetNamespace, "AnimationSetData");

        Assert.Equal(2, data.Animations!.Count);
        Assert.Equal("idle", data.Animations[0].Name);
        Assert.Null(data.Animations[0].Looping);
        Assert.Null(data.Animations[0].Speed);
        Assert.Null(data.Animations[0].Flip);
        Assert.Equal("walk", data.Animations[1].Name);
        Assert.False(data.Animations[1].Looping!.Value);
        Assert.Equal(1.5f, data.Animations[1].Speed!.Value);
        Assert.Equal("horizontal", data.Animations[1].Flip);
    }

    [Fact]
    public void AnimationSetXml_ParsesFlipAliases()
    {
        var xml = $"""
            <AnimationSetData xmlns="{SetNamespace}">
              <Animation>
                <Name>spin</Name>
                <Sprite>Sprites/spin.xml</Sprite>
                <Flip>x, y</Flip>
              </Animation>
            </AnimationSetData>
            """;

        var data = Deserialize<AnimationSetAsset.AnimationSetDataXml>(xml, SetNamespace, "AnimationSetData");

        Assert.Equal("x, y", data.Animations![0].Flip);
    }

    [Fact]
    public void AnimationSetXml_MissingAnimations_ReturnsNullList()
    {
        var xml = $"<AnimationSetData xmlns=\"{SetNamespace}\" />";

        var data = Deserialize<AnimationSetAsset.AnimationSetDataXml>(xml, SetNamespace, "AnimationSetData");

        Assert.Empty(data.Animations ?? new System.Collections.Generic.List<AnimationSetAsset.AnimationSetDataXml.AnimationXml>());
    }
}
