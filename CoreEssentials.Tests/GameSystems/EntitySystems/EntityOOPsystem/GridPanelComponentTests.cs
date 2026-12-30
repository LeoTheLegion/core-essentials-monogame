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

    // ===== PanelComponent 9-slice =====

    [Fact]
    public void ComputeNineSliceRegions_Stretched_ProducesNineRegionsWithFixedCorners()
    {
        var regions = PanelComponent.ComputeNineSliceRegions(
            textureWidth: 192, textureHeight: 64,
            borderLeft: 32, borderRight: 32, borderTop: 16, borderBottom: 16,
            destWidth: 400, destHeight: 200, tileEdges: false);

        Assert.Equal(9, regions.Count);

        // Top-left corner: natural size, at the origin.
        Assert.Equal((new Rectangle(0, 0, 32, 16), new Vector2(0, 0), new Vector2(32, 16)), regions[0]);
        // Top-right corner: natural size, flush with the right edge.
        Assert.Equal((new Rectangle(160, 0, 32, 16), new Vector2(368, 0), new Vector2(32, 16)), regions[1]);
        // Bottom-left corner.
        Assert.Equal((new Rectangle(0, 48, 32, 16), new Vector2(0, 184), new Vector2(32, 16)), regions[2]);
        // Bottom-right corner.
        Assert.Equal((new Rectangle(160, 48, 32, 16), new Vector2(368, 184), new Vector2(32, 16)), regions[3]);
        // Top edge: source spans the middle, destination fills between the corners.
        Assert.Equal((new Rectangle(32, 0, 128, 16), new Vector2(32, 0), new Vector2(336, 16)), regions[4]);
        // Center: fills the remaining interior.
        Assert.Equal((new Rectangle(32, 16, 128, 32), new Vector2(32, 16), new Vector2(336, 168)), regions[8]);
    }

    [Fact]
    public void ComputeNineSliceRegions_Tiled_RepeatsEdgesAtNaturalSizeAndClipsLastTile()
    {
        var regions = PanelComponent.ComputeNineSliceRegions(
            textureWidth: 192, textureHeight: 64,
            borderLeft: 32, borderRight: 32, borderTop: 16, borderBottom: 16,
            destWidth: 400, destHeight: 200, tileEdges: true);

        // 4 corners + top edge (3 tiles: 128, 128, 80) + bottom edge (3) + left edge
        // (6 tiles: 32 x5, 8) + right edge (6) + center (3 x 6 = 18).
        Assert.Equal(4 + 3 + 3 + 6 + 6 + 18, regions.Count);

        // First top-edge tile is natural size; the last is clipped to the remainder.
        Assert.Equal((new Rectangle(32, 0, 128, 16), new Vector2(32, 0), new Vector2(128, 16)), regions[4]);
        Assert.Equal((new Rectangle(32, 0, 80, 16), new Vector2(288, 0), new Vector2(80, 16)), regions[6]);
        // Last left-edge tile is clipped vertically.
        Assert.Equal((new Rectangle(0, 16, 32, 8), new Vector2(0, 176), new Vector2(32, 8)), regions[15]);
    }

    [Fact]
    public void ComputeNineSliceRegions_BordersClampedToHalfTexture()
    {
        var regions = PanelComponent.ComputeNineSliceRegions(
            textureWidth: 192, textureHeight: 64,
            borderLeft: 200, borderRight: 200, borderTop: 100, borderBottom: 100,
            destWidth: 400, destHeight: 200, tileEdges: false);

        // Borders clamp to 96/32, leaving a zero-width center column and zero-height
        // center row: only the four corners remain.
        Assert.Equal(4, regions.Count);
        Assert.Equal(new Rectangle(0, 0, 96, 32), regions[0].Source);
        Assert.Equal(new Rectangle(96, 0, 96, 32), regions[1].Source);
    }

    [Fact]
    public void ComputeNineSliceRegions_DestinationSmallerThanBorders_CornersDoNotOverlap()
    {
        var regions = PanelComponent.ComputeNineSliceRegions(
            textureWidth: 192, textureHeight: 64,
            borderLeft: 32, borderRight: 32, borderTop: 16, borderBottom: 16,
            destWidth: 40, destHeight: 20, tileEdges: false);

        Assert.Equal(4, regions.Count);
        Assert.Equal(new Vector2(20, 0), regions[1].Position);
        Assert.Equal(new Vector2(20, 10), regions[3].Position);
    }

    [Fact]
    public void ComputeNineSliceRegions_ZeroBorderOnOneAxis_OmitsThatAxisRegions()
    {
        var regions = PanelComponent.ComputeNineSliceRegions(
            textureWidth: 192, textureHeight: 64,
            borderLeft: 32, borderRight: 32, borderTop: 0, borderBottom: 0,
            destWidth: 400, destHeight: 200, tileEdges: false);

        // No top/bottom borders: only left/right edges and the center remain.
        Assert.Equal(3, regions.Count);
        Assert.Equal(new Rectangle(0, 0, 32, 64), regions[0].Source);
        Assert.Equal(new Rectangle(160, 0, 32, 64), regions[1].Source);
        Assert.Equal(new Rectangle(32, 0, 128, 64), regions[2].Source);
    }

}
