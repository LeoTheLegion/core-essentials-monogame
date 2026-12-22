using Microsoft.Xna.Framework;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Lays out child entities in a single row or column. Every <see cref="Update"/>
/// positions each visible child's <see cref="Entity.LocalPosition"/> along the
/// stack axis, starting at <see cref="Padding"/> from the owning entity's edge
/// and advancing by the child's extent plus <see cref="Spacing"/>.
/// </summary>
/// <remarks>
/// Children are laid out in <see cref="Entity.Children"/> order. Inactive
/// children and children whose GUI component is invisible are skipped and do
/// not consume space. A child's extent comes from a sibling
/// <see cref="PanelComponent"/>, <see cref="LabelComponent"/> or
/// <see cref="ButtonComponent"/> when present, falling back to
/// <see cref="Entity.GetSize"/>.
/// </remarks>
public class StackComponent : EntityComponent
{
    /// <summary>Gets or sets the inset in pixels from the owning entity's edge.</summary>
    public float Padding { get; set; } = 16f;

    /// <summary>Gets or sets the gap in pixels between consecutive children.</summary>
    public float Spacing { get; set; } = 12f;

    /// <summary>Gets or sets whether children stack left to right (true) or top to bottom (false).</summary>
    public bool Horizontal { get; set; }

    /// <summary>Initializes a new instance of the <see cref="StackComponent"/> class (vertical stack, 16px padding, 12px spacing).</summary>
    public StackComponent()
    {
    }

    /// <inheritdoc />
    public override void Update(GameTime gameTime)
    {
        if (Owner == null)
            return;

        var cursor = Padding;
        foreach (var child in Owner.Children)
        {
            if (!child.GetActive() || !IsVisible(child))
                continue;

            var extent = GetChildExtent(child);
            if (Horizontal)
            {
                child.LocalPosition = new Vector2(cursor, Padding);
                cursor += extent.X + Spacing;
            }
            else
            {
                child.LocalPosition = new Vector2(Padding, cursor);
                cursor += extent.Y + Spacing;
            }
        }
    }

    private static bool IsVisible(Entity child)
    {
        foreach (var component in child.Components)
        {
            if (component is PanelComponent panel && !panel.Visible)
                return false;
            if (component is LabelComponent label && !label.Visible)
                return false;
            if (component is ButtonComponent button && !button.Visible)
                return false;
        }

        return true;
    }

    private static Vector2 GetChildExtent(Entity child)
    {
        foreach (var component in child.Components)
        {
            Vector2 size = component switch
            {
                PanelComponent panel => new Vector2(panel.Width, panel.Height),
                LabelComponent label => new Vector2(label.Width, label.Height),
                ButtonComponent button => new Vector2(button.Width, button.Height),
                _ => Vector2.Zero,
            };
            if (size.X > 0f || size.Y > 0f)
                return size;
        }

        return child.GetSize();
    }
}
