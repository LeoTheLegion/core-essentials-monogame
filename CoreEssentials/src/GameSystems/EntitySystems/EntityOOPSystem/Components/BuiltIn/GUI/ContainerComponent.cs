namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Groups show/hide for a panel-like subtree. Toggling <see cref="Visible"/> activates
/// or deactivates the owning entity, which cascades to all descendants via
/// <see cref="Entity.SetActive"/>.
/// </summary>
public class ContainerComponent : EntityComponent
{
    private bool _visible = true;

    /// <summary>Gets or sets whether the container and its subtree are shown. Safe to set before or after attach.</summary>
    public bool Visible
    {
        get => _visible;
        set
        {
            _visible = value;
            // Owner is null until attached; the stored value is applied on attach below.
            Owner?.SetActive(value);
        }
    }

    /// <summary>Shows the container and its subtree.</summary>
    public void Show() => Visible = true;

    /// <summary>Hides the container and its subtree.</summary>
    public void Hide() => Visible = false;

    /// <inheritdoc />
    public override void OnAttach()
    {
        base.OnAttach();
        // Apply a Visible value set before attach (Owner was null then).
        if (!_visible)
            Owner?.SetActive(false);
    }
}
