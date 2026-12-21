using Microsoft.Xna.Framework;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

namespace CoreEssentials.Playground.Components;

/// <summary>
/// Declaratively reproduces the save/load GUI buttons, so the scene can be pure
/// data. On attach it creates two child entities carrying <see cref="ButtonComponent"/>s
/// (save and load) at configurable positions/sizes, wires their clicks to the owning
/// entity system's <c>SaveState</c>/<c>LoadState</c>, and parents them under the
/// owning entity so a scene unload removes them with the tree.
/// <code>
/// &lt;Component Type="SaveLoadButtonsComponent"&gt;
///   &lt;Properties&gt;
///     &lt;Property Name="SaveFilePath" Value="PhysicsScene_Save.xml" /&gt;
///     &lt;Property Name="SaveButtonLabel" Value="Save Physics Scene" /&gt;
///     &lt;Property Name="LoadButtonLabel" Value="Load Physics Scene" /&gt;
///   &lt;/Properties&gt;
/// &lt;/Component&gt;
/// </code>
/// Child creation, button wiring, and the save/load calls are small
/// <c>protected virtual</c> seams so unit tests can observe them without a live
/// GUI engine or entity system.
/// </summary>
public class SaveLoadButtonsComponent : EntityComponent
{
    /// <summary>The file path used for both saving and loading scene state.</summary>
    public string SaveFilePath { get; set; } = "PhysicsScene_Save.xml";

    /// <summary>The display text on the save button.</summary>
    public string SaveButtonLabel { get; set; } = "Save Physics Scene";

    /// <summary>The display text on the load button.</summary>
    public string LoadButtonLabel { get; set; } = "Load Physics Scene";

    /// <summary>Position of the save button (pixels).</summary>
    public Vector2 SaveButtonPosition { get; set; } = new(20, 20);

    /// <summary>Position of the load button (pixels).</summary>
    public Vector2 LoadButtonPosition { get; set; } = new(20, 80);

    private ButtonComponent? _saveButton;
    private ButtonComponent? _loadButton;
    private Entity? _saveHost;
    private Entity? _loadHost;

    /// <inheritdoc />
    public override void OnAttach()
    {
        _saveHost = CreateButtonHost(ButtonSlot.Save, SaveButtonPosition, SaveButtonLabel, Save);
        _loadHost = CreateButtonHost(ButtonSlot.Load, LoadButtonPosition, LoadButtonLabel, Load);

        // Children created here (after the scene's subtree build) are not in the
        // system's flat entity list, so Update/Render would never reach them.
        // Adopt the whole subtree so the buttons update and draw.
        if (_saveHost != null)
            EntitySystem?.AdoptEntity(_saveHost);
        if (_loadHost != null)
            EntitySystem?.AdoptEntity(_loadHost);
    }

    /// <inheritdoc />
    public override void OnDetach()
    {
        if (_saveButton != null)
        {
            _saveButton.Clicked -= Save;
            _saveButton = null;
        }
        if (_loadButton != null)
        {
            _loadButton.Clicked -= Load;
            _loadButton = null;
        }

        if (_saveHost != null)
        {
            EntitySystem?.DetachEntity(_saveHost);
            if (Owner != null)
                Owner.RemoveChild(_saveHost);
        }
        if (_loadHost != null)
        {
            EntitySystem?.DetachEntity(_loadHost);
            if (Owner != null)
                Owner.RemoveChild(_loadHost);
        }

        _saveHost = null;
        _loadHost = null;
    }

    // ── Testability seams ────────────────────────────────────────────────────────

    /// <summary>Which button a host represents, so tests can tell save from load.</summary>
    protected enum ButtonSlot { Save, Load }

    /// <summary>
    /// Creates a child entity carrying a <see cref="ButtonComponent"/> at the given
    /// position, parents it under the owning entity, and wires its click. Virtual so
    /// unit tests can observe creation and wiring.
    /// </summary>
    protected virtual Entity? CreateButtonHost(ButtonSlot slot, Vector2 position, string label, System.Action onClick)
    {
        if (Owner == null)
            return null;

        var host = new GameObjectEntity();
        Owner.AddChild(host);
        host.LocalPosition = position; // parented: LocalPosition is the canvas-relative offset

        var button = CreateButton(label);
        if (button == null)
            return host;

        button.Clicked += onClick;
        host.AddComponent(button);

        if (slot == ButtonSlot.Save)
            _saveButton = button;
        else
            _loadButton = button;

        return host;
    }

    /// <summary>Creates the button for a host. Virtual so unit tests can inject a recording button.</summary>
    protected virtual ButtonComponent? CreateButton(string label)
        => new ButtonComponent(label)
        {
            FontAsset = "Fonts/base",
            BackgroundTint = new Color(40, 40, 40, 200),
        };

    /// <summary>Saves the entity system's state to <see cref="SaveFilePath"/>.</summary>
    protected virtual void Save()
        => EntitySystem?.SaveState(SaveFilePath);

    /// <summary>Loads the entity system's state from <see cref="SaveFilePath"/>.</summary>
    protected virtual void Load()
        => EntitySystem?.LoadState(SaveFilePath);
}
