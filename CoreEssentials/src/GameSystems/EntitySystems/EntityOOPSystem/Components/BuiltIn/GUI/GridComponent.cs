using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Lays out child entities into a proportion-weighted grid of rows and columns.
/// Each child is assigned a row and column (via <see cref="SetRow"/>/<see cref="SetColumn"/>);
/// every <see cref="Update"/> positions the child's <see cref="Entity.LocalPosition"/>
/// at its cell's top-left corner, relative to this component's owning entity.
/// </summary>
/// <remarks>
/// Row and column extents come from the owning entity's <see cref="Entity.GetSize"/>
/// when available (e.g. a <see cref="PanelComponent"/> sibling), falling back to the
/// explicit <see cref="Width"/>/<see cref="Height"/>. Proportions default to equal
/// weights; <see cref="RowProportions"/>/<see cref="ColumnProportions"/> accept a
/// weight per track (missing entries count as 1).
/// </remarks>
public class GridComponent : EntityComponent, IDrawableComponent
{
    private readonly Dictionary<Entity, int> _rows = new();
    private readonly Dictionary<Entity, int> _columns = new();

    /// <summary>Gets or sets the fallback grid width in pixels (unscaled), used when the owning entity reports no size.</summary>
    public float Width { get; set; }

    /// <summary>Gets or sets the fallback grid height in pixels (unscaled), used when the owning entity reports no size.</summary>
    public float Height { get; set; }

    /// <summary>Gets the row weight per track. Values represent relative sizing weights (e.g. 1, 2, 1 means the middle row is twice as tall).</summary>
    public List<float> RowProportions { get; } = new();

    /// <summary>Gets the column weight per track. Values represent relative sizing weights (e.g. 1, 2 means the second column is twice as wide).</summary>
    public List<float> ColumnProportions { get; } = new();

    /// <summary>Gets or sets the spacing between rows in pixels.</summary>
    public float RowSpacing { get; set; }

    /// <summary>Gets or sets the spacing between columns in pixels.</summary>
    public float ColumnSpacing { get; set; }

    /// <summary>Gets or sets the background tint drawn behind the grid cells. Null (the default) draws nothing.</summary>
    public Color? BackgroundTint { get; set; }

    /// <inheritdoc />
    public override void Update(GameTime gameTime)
    {
        if (Owner == null)
            return;

        var (width, height) = GetGridSize();
        var rowBounds = ComputeTrackBounds(height, RowSpacing, RowProportions);
        var columnBounds = ComputeTrackBounds(width, ColumnSpacing, ColumnProportions);

        foreach (var child in Owner.Children)
        {
            if (!_rows.TryGetValue(child, out int row) || !_columns.TryGetValue(child, out int column))
                continue;

            if (row < 0 || row >= rowBounds.Count || column < 0 || column >= columnBounds.Count)
                continue;

            child.LocalPosition = new Vector2(columnBounds[column].Start, rowBounds[row].Start);
        }
    }

    /// <summary>Assigns <paramref name="child"/> to <paramref name="rowIndex"/> in this grid.</summary>
    public void SetRow(Entity child, int rowIndex) => _rows[child ?? throw new ArgumentNullException(nameof(child))] = rowIndex;

    /// <summary>Assigns <paramref name="child"/> to <paramref name="columnIndex"/> in this grid.</summary>
    public void SetColumn(Entity child, int columnIndex) => _columns[child ?? throw new ArgumentNullException(nameof(child))] = columnIndex;

    /// <summary>Gets the row index of <paramref name="child"/>, or -1 if not assigned.</summary>
    public int GetRow(Entity child) => child != null && _rows.TryGetValue(child, out int row) ? row : -1;

    /// <summary>Gets the column index of <paramref name="child"/>, or -1 if not assigned.</summary>
    public int GetColumn(Entity child) => child != null && _columns.TryGetValue(child, out int column) ? column : -1;

    /// <summary>Removes all row/column assignments, leaving child positions untouched.</summary>
    public void ClearAssignments()
    {
        _rows.Clear();
        _columns.Clear();
    }

    /// <inheritdoc />
    public void Draw(Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch)
        => Draw(new SpriteBatchGuiDrawTarget(spriteBatch));

    /// <summary>
    /// Draws the grid's background quad (when <see cref="BackgroundTint"/> is set).
    /// Visible to tests so background calls can be asserted without a graphics device.
    /// </summary>
    internal void Draw(IGuiDrawTarget target)
    {
        if (!BackgroundTint.HasValue || Owner == null)
            return;

        var (width, height) = GetGridSize();
        if (width <= 0 || height <= 0)
            return;

        target.DrawRectangle(Owner.Position, new Vector2(width, height) * Owner.Scale, BackgroundTint.Value);
    }

    /// <summary>
    /// Computes the (start, size) of each track along one axis: the total extent is
    /// split by <paramref name="proportions"/> weights, with <paramref name="spacing"/>
    /// reserved between tracks. Exposed for tests so layout math can be asserted
    /// without a graphics device.
    /// </summary>
    internal static List<(float Start, float Size)> ComputeTrackBounds(float extent, float spacing, IReadOnlyList<float> proportions)
    {
        var count = Math.Max(1, proportions.Count);
        var totalWeight = 0f;
        for (int i = 0; i < count; i++)
            totalWeight += i < proportions.Count ? Math.Max(0f, proportions[i]) : 1f;

        var available = Math.Max(0f, extent - spacing * (count - 1));
        var bounds = new List<(float Start, float Size)>(count);
        var cursor = 0f;
        for (int i = 0; i < count; i++)
        {
            var weight = i < proportions.Count ? Math.Max(0f, proportions[i]) : 1f;
            var size = totalWeight <= 0f ? available / count : available * (weight / totalWeight);
            bounds.Add((cursor, size));
            cursor += size + spacing;
        }

        return bounds;
    }

    private (float Width, float Height) GetGridSize()
    {
        var entitySize = Owner?.GetSize() ?? Vector2.Zero;
        return (entitySize.X > 0 ? entitySize.X : Width, entitySize.Y > 0 ? entitySize.Y : Height);
    }
}
