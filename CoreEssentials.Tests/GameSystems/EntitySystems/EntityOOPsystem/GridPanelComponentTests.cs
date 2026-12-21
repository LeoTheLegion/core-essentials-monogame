using System;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem;

public class GridPanelComponentTests
{
    private sealed class TestEntity : Entity
    {
        public override void Update(GameTime gameTime) { }
        public override void Render(SpriteBatch spriteBatch) { }
    }

    // ===== GridComponent.ComputeTrackBounds =====

    [Fact]
    public void ComputeTrackBounds_EqualProportions_SplitEvenly()
    {
        var bounds = GridComponent.ComputeTrackBounds(200, 0, new float[] { 1, 1 });

        Assert.Equal((0f, 100f), bounds[0]);
        Assert.Equal((100f, 100f), bounds[1]);
    }

    [Fact]
    public void ComputeTrackBounds_WeightedProportions_SplitByWeight()
    {
        var bounds = GridComponent.ComputeTrackBounds(300, 0, new float[] { 1, 2 });

        Assert.Equal((0f, 100f), bounds[0]);
        Assert.Equal((100f, 200f), bounds[1]);
    }

    [Fact]
    public void ComputeTrackBounds_Spacing_ReservedBetweenTracks()
    {
        var bounds = GridComponent.ComputeTrackBounds(210, 10, new float[] { 1, 1 });

        Assert.Equal((0f, 100f), bounds[0]);
        Assert.Equal((110f, 100f), bounds[1]);
    }

    [Fact]
    public void ComputeTrackBounds_EmptyProportions_SingleTrack()
    {
        var bounds = GridComponent.ComputeTrackBounds(50, 0, Array.Empty<float>());

        Assert.Single(bounds);
        Assert.Equal((0f, 50f), bounds[0]);
    }

    [Fact]
    public void ComputeTrackBounds_ExtentSmallerThanSpacing_ClampsToZero()
    {
        var bounds = GridComponent.ComputeTrackBounds(10, 20, new float[] { 1, 1 });

        Assert.All(bounds, b => Assert.Equal(0f, b.Size));
    }

    // ===== GridComponent placement =====

    [Fact]
    public void Update_PositionsChildrenAtCellTopLeft()
    {
        var root = new TestEntity();
        var grid = root.AddComponent(new GridComponent { Width = 210, Height = 110, RowSpacing = 10, ColumnSpacing = 10 });
        grid.RowProportions.AddRange(new[] { 1f, 1f });
        grid.ColumnProportions.AddRange(new[] { 1f, 1f });

        var child = new TestEntity();
        root.AddChild(child);
        grid.SetRow(child, 1);
        grid.SetColumn(child, 1);

        grid.Update(new GameTime());

        // Cells are 100x50 (spacing reserved); row 1 / column 1 starts at (110, 60).
        Assert.Equal(new Vector2(110, 60), child.LocalPosition);
    }

    [Fact]
    public void Update_UnassignedChildren_AreLeftAlone()
    {
        var root = new TestEntity();
        var grid = root.AddComponent(new GridComponent { Width = 100, Height = 100 });
        var child = new TestEntity();
        root.AddChild(child);
        child.LocalPosition = new Vector2(7, 9);

        grid.Update(new GameTime());

        Assert.Equal(new Vector2(7, 9), child.LocalPosition);
    }

    [Fact]
    public void Update_OutOfRangeAssignment_IsIgnored()
    {
        var root = new TestEntity();
        var grid = root.AddComponent(new GridComponent { Width = 100, Height = 100 });
        var child = new TestEntity();
        root.AddChild(child);
        grid.SetRow(child, 5);
        grid.SetColumn(child, 0);

        grid.Update(new GameTime());

        Assert.Equal(Vector2.Zero, child.LocalPosition);
    }

    [Fact]
    public void GetRow_GetColumn_ReturnMinusOneWhenUnassigned()
    {
        var grid = new GridComponent();
        var child = new TestEntity();

        Assert.Equal(-1, grid.GetRow(child));
        Assert.Equal(-1, grid.GetColumn(child));
    }

    // ===== GridComponent background draw =====

    [Fact]
    public void Draw_WithBackgroundTint_DrawsQuadAtOwnerPosition()
    {
        var root = new TestEntity { Position = new Vector2(5, 6) };
        var grid = root.AddComponent(new GridComponent
        {
            Width = 100,
            Height = 50,
            BackgroundTint = new Color(0, 0, 0, 100),
        });

        var target = new RecordingDrawTarget();
        grid.Draw(target);

        var rect = Assert.Single(target.Rectangles);
        Assert.Equal(new Vector2(5, 6), rect.Position);
        Assert.Equal(new Vector2(100, 50), rect.Size);
        Assert.Equal(new Color(0, 0, 0, 100), rect.Color);
    }

    [Fact]
    public void Draw_WithoutBackgroundTint_DrawsNothing()
    {
        var root = new TestEntity();
        var grid = root.AddComponent(new GridComponent { Width = 100, Height = 50 });

        var target = new RecordingDrawTarget();
        grid.Draw(target);

        Assert.Empty(target.Rectangles);
    }

    // ===== PanelComponent draw =====

    [Fact]
    public void Draw_WithTint_DrawsScaledQuad()
    {
        var entity = new TestEntity { Position = new Vector2(10, 20), Scale = new Vector2(2, 1) };
        var panel = entity.AddComponent(new PanelComponent
        {
            Width = 100,
            Height = 50,
            BackgroundTint = Color.Red,
        });

        var target = new RecordingDrawTarget();
        panel.Draw(target);

        var rect = Assert.Single(target.Rectangles);
        Assert.Equal(new Vector2(10, 20), rect.Position);
        Assert.Equal(new Vector2(200, 50), rect.Size);
        Assert.Equal(Color.Red, rect.Color);
    }

    [Fact]
    public void Draw_ZeroSize_DrawsNothing()
    {
        var entity = new TestEntity();
        var panel = entity.AddComponent(new PanelComponent { BackgroundTint = Color.Red });

        var target = new RecordingDrawTarget();
        panel.Draw(target);

        Assert.Empty(target.Rectangles);
    }

    [Fact]
    public void Draw_Invisible_DrawsNothing()
    {
        var entity = new TestEntity();
        var panel = entity.AddComponent(new PanelComponent
        {
            Width = 100,
            Height = 50,
            BackgroundTint = Color.Red,
            Visible = false,
        });

        var target = new RecordingDrawTarget();
        panel.Draw(target);

        Assert.Empty(target.Rectangles);
    }
}
