using System;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using Microsoft.Xna.Framework.Input;
using Xunit;
using CoreEssentials.Assets;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Serialization;
using CoreEssentials.Playground.Components;
using CoreEssentials.Tests;

namespace CoreEssentials.Tests.Playground;

/// <summary>
/// AnimatorComponent demo: the scene declares an AnimatorComponent + key-toggle shell and a
/// child entity resolved by track path, and the shell flips its bool parameter on the key.
/// </summary>
public class AnimatorDemoTests
{
    private class RecordingBoolKey : AnimatorBoolKeyComponent
    {
        public readonly System.Collections.Generic.List<bool> Applied = new();
        protected override void ApplyBool(bool value) => Applied.Add(value);
    }

    [Fact]
    public void AnimatorDemoScene_Parses_WithAnimatorComponentAndChild()
    {
        StageContentFile("Templates/TextTemplate.xml");
        AssetManager.Init(new MockContentManager());

        var scene = SceneParser.Parse(ReadSourceContentFile("Scenes/AnimatorDemoScene.xml"));
        var sys = Assert.Single(scene.Systems);
        Assert.Single(sys.Prefabs);
        Assert.Contains(sys.Prefabs, p => p.Name == "TextPrefab" && p.Asset == "Templates/TextTemplate.xml");

        var demo = FindById(sys.Entities, "demoCharacter");
        Assert.NotNull(demo);
        var animator = demo.DeclaredComponents.Single(c => c.Type.EndsWith("AnimatorComponent"));
        Assert.Equal("Animations/demo_controller.xml", animator.Properties["ControllerAsset"]);
        Assert.Equal("true", animator.Properties["PlayOnAttach"]);
        var shell = demo.DeclaredComponents.Single(c => c.Type.EndsWith("AnimatorBoolKeyComponent"));
        Assert.Equal("Space", shell.Properties["TriggerKey"]);
        Assert.Equal("Spinning", shell.Properties["ParameterName"]);

        var arm = Assert.Single(demo.Children);
        Assert.Equal("arm", arm.Id);
        Assert.Contains(arm.DeclaredComponents, c => c.Type.EndsWith("SpriteComponent"));
    }

    [Fact]
    public void ScenesManifest_Registers_AnimatorDemoScene()
    {
        var manifest = ReadSourceContentFile("scenes.xml");
        Assert.Contains("Scenes/AnimatorDemoScene.xml", manifest);
    }

    [Fact]
    public void DemoIdleClip_Parses_WithOwnerAndArmPaths()
    {
        var data = Deserialize<AnimationClipAsset.AnimationClipDataXml>(
            ReadSourceContentFile("Animations/demo_idle_clip.xml"),
            "https://schemas.coreessentials.monogame/2025/animationclip", "AnimationClipData");

        Assert.NotNull(data);
        Assert.Equal("demo_idle", data!.Name);
        Assert.Equal("Loop", data.WrapMode);
        var ownerTrack = Assert.Single(data.Tracks!.Where(t => t.Path == ""));
        Assert.Equal("localPosition.y", ownerTrack.Property);
        var armTrack = Assert.Single(data.Tracks!.Where(t => t.Path == "arm"));
        Assert.Equal("localRotation", armTrack.Property);
    }

    [Fact]
    public void DemoController_Parses_WithDefaultStateAndSpinningTransitions()
    {
        var data = Deserialize<AnimatorControllerAsset.AnimatorControllerDataXml>(
            ReadSourceContentFile("Animations/demo_controller.xml"),
            "https://schemas.coreessentials.monogame/2025/animatorcontroller", "AnimatorControllerData");

        Assert.NotNull(data);
        var idle = data!.States!.Single(s => s.Name == "Idle");
        Assert.True(idle.IsDefault!.Value);
        Assert.Equal("Animations/demo_idle_clip.xml", idle.Clip);
        var spinning = Assert.Single(data.Parameters!);
        Assert.Equal("Spinning", spinning.Name);
        Assert.Equal("bool", spinning.Type);
        var idleToSpin = Assert.Single(data.Transitions!.Where(t => t.From == "Idle" && t.To == "Spin"));
        Assert.Equal("IsTrue", idleToSpin.Conditions![0].Operator);
        var spinToIdle = Assert.Single(data.Transitions!.Where(t => t.From == "Spin" && t.To == "Idle"));
        Assert.Equal("IsFalse", spinToIdle.Conditions![0].Operator);
    }

    [Fact]
    public void AnimatorBoolKey_Toggles_Only_On_Trigger_Key()
    {
        var comp = new RecordingBoolKey { TriggerKey = Keys.Space, ParameterName = "Spinning" };

        comp.HandleKey(Keys.Q);
        Assert.Empty(comp.Applied);

        comp.HandleKey(Keys.Space);
        comp.HandleKey(Keys.Space);
        Assert.Equal(new[] { true, false }, comp.Applied);
    }

    private static T Deserialize<T>(string xml, string ns, string rootElement) where T : class
    {
        var overrides = new XmlAttributeOverrides();
        overrides.Add(typeof(T), new XmlAttributes
        {
            XmlRoot = new XmlRootAttribute { ElementName = rootElement, Namespace = ns }
        });
        return (T)new XmlSerializer(typeof(T), overrides).Deserialize(
            new System.Xml.XmlTextReader(new System.IO.StringReader(xml)))!;
    }

    private static EntityDefinition? FindById(System.Collections.Generic.List<EntityDefinition> entities, string id)
        => entities.FirstOrDefault(e => e.Id == id);

    private static void StageContentFile(string name) => WriteContentAsset(name, ReadSourceContentFile(name));

    private static string ReadSourceContentFile(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 12 && dir != null; i++)
        {
            var candidate = Path.Combine(dir.FullName, "CoreEssentials.Playground", "Content", name);
            if (File.Exists(candidate))
                return File.ReadAllText(candidate);
            dir = dir.Parent;
        }
        throw new FileNotFoundException($"Could not locate source Content file '{name}'.", name);
    }

    private static void WriteContentAsset(string fileName, string xml)
    {
        var filePath = Path.Combine(AppContext.BaseDirectory, "Content", fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, xml);
    }
}
