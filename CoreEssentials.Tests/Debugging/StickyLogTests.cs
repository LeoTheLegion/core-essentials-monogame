using System.Collections.Generic;
using CoreEssentials.Debugging;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Xunit;

namespace CoreEssentials.Tests.Debugging;

/// <summary>
/// Tests for the entity-based <see cref="StickyLog"/>: it owns a root entity with a
/// <see cref="CanvasComponent"/> and <see cref="GridComponent"/>, plus one child
/// entity per key/value <see cref="LabelComponent"/>. No graphics device or GUI
/// engine is required — font resolution fails soft (no font loaded) and labels
/// simply measure as zero, which the tests tolerate.
/// </summary>
public class StickyLogTests
{
    [Fact]
    public void LoadGUI_CreatesRootEntityWithCanvasAndGrid()
    {
        var stickyLog = new StickyLog();
        stickyLog.LoadGUI();

        var rootField = typeof(StickyLog).GetField("_root",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var root = Assert.IsAssignableFrom<GameObjectEntity>(rootField!.GetValue(stickyLog));

        Assert.NotNull(root.GetComponent<CanvasComponent>());
        Assert.NotNull(root.GetComponent<GridComponent>());
        Assert.Equal(new Vector2(10, 10), root.Position);
    }

    [Fact]
    public void LoadGUI_IsIdempotent_RebuildsTree()
    {
        var stickyLog = new StickyLog();
        stickyLog.LoadGUI();
        stickyLog.Log("A", "1");

        stickyLog.LoadGUI();

        Assert.Empty(GetEntries(stickyLog));
    }

    [Fact]
    public void Log_CreatesNewLabelWhenKeyDoesNotExist()
    {
        var stickyLog = new StickyLog();
        stickyLog.LoadGUI();

        stickyLog.Log("TestKey", "TestValue");

        var entries = GetEntries(stickyLog);
        Assert.True(entries.ContainsKey("TestKey"));
        Assert.Equal("TestValue", entries["TestKey"].Text);
    }

    [Fact]
    public void Log_UpdatesExistingLabelWhenKeyExists()
    {
        var stickyLog = new StickyLog();
        stickyLog.LoadGUI();
        stickyLog.Log("TestKey", "InitialValue");

        stickyLog.Log("TestKey", "UpdatedValue");

        Assert.Equal("UpdatedValue", GetEntries(stickyLog)["TestKey"].Text);
    }

    [Fact]
    public void Log_WithoutLoadGUI_IsIgnored()
    {
        var stickyLog = new StickyLog();

        stickyLog.Log("TestKey", "TestValue"); // must not throw

        Assert.Empty(GetEntries(stickyLog));
    }

    [Fact]
    public void IsVisible_TogglesRootActive()
    {
        var stickyLog = new StickyLog();
        stickyLog.LoadGUI();

        Assert.True(stickyLog.IsVisible);

        stickyLog.IsVisible = false;
        Assert.False(stickyLog.IsVisible);

        stickyLog.IsVisible = true;
        Assert.True(stickyLog.IsVisible);
    }

    [Fact]
    public void Update_DoesNotThrow()
    {
        var stickyLog = new StickyLog();
        stickyLog.LoadGUI();
        stickyLog.Log("A", "1");

        Assert.Null(Record.Exception(() => stickyLog.Update(new GameTime())));
    }

    [Fact]
    public void Update_PositionsChildrenIntoGridCells()
    {
        var stickyLog = new StickyLog();
        stickyLog.LoadGUI();
        stickyLog.Log("Key", "Value");

        stickyLog.Update(new GameTime());

        var root = GetRoot(stickyLog);
        Assert.Equal(2, root.Children.Count);
        // Column 0 starts at 0; column 1 starts after column 0 (292px available at
        // 1:2 of 300 minus 8px spacing => 97.33px) plus the 8px column spacing.
        Assert.Equal(0f, root.Children[0].LocalPosition.X);
        Assert.Equal(105.33334f, root.Children[1].LocalPosition.X, 4);
        Assert.Equal(0f, root.Children[0].LocalPosition.Y);
        Assert.Equal(0f, root.Children[1].LocalPosition.Y);
    }

    [Fact]
    public void SetPosition_UpdatesRootPosition()
    {
        var stickyLog = new StickyLog();
        stickyLog.LoadGUI();

        stickyLog.SetPosition(new Vector2(100, 200));

        Assert.Equal(new Vector2(100, 200), GetRoot(stickyLog).Position);
    }

    [Fact]
    public void Remove_RemovesSpecificLogEntry()
    {
        var stickyLog = new StickyLog();
        stickyLog.LoadGUI();
        stickyLog.Log("Key1", "Value1");
        stickyLog.Log("Key2", "Value2");

        stickyLog.Remove("Key1");

        var entries = GetEntries(stickyLog);
        Assert.False(entries.ContainsKey("Key1"));
        Assert.True(entries.ContainsKey("Key2"));
    }

    [Fact]
    public void Remove_UnknownKey_DoesNotThrow()
    {
        var stickyLog = new StickyLog();
        stickyLog.LoadGUI();

        Assert.Null(Record.Exception(() => stickyLog.Remove("missing")));
    }

    [Fact]
    public void Clear_RemovesAllLogEntries()
    {
        var stickyLog = new StickyLog();
        stickyLog.LoadGUI();
        stickyLog.Log("Key1", "Value1");
        stickyLog.Log("Key2", "Value2");

        stickyLog.Clear();

        Assert.Empty(GetEntries(stickyLog));
        Assert.Empty(GetRoot(stickyLog).Children);
    }

    private static Dictionary<string, LabelComponent> GetEntries(StickyLog stickyLog)
    {
        var field = typeof(StickyLog).GetField("_log",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return (Dictionary<string, LabelComponent>)field!.GetValue(stickyLog)!;
    }

    private static GameObjectEntity GetRoot(StickyLog stickyLog)
    {
        var field = typeof(StickyLog).GetField("_root",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return (GameObjectEntity)field!.GetValue(stickyLog)!;
    }
}
