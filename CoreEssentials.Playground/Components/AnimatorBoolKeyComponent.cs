using System;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using CoreEssentials.Inputs;
using Microsoft.Xna.Framework.Input;

namespace CoreEssentials.Playground.Components;

/// <summary>
/// Toggles a bool <see cref="AnimatorComponent"/> parameter on the owning entity when a
/// configured key is released, purely from data:
/// <code>
/// &lt;Component Type="CoreEssentials.Playground.Components.AnimatorBoolKeyComponent"&gt;
///   &lt;Properties&gt;
///     &lt;Property Name="TriggerKey" Value="Space" /&gt;
///     &lt;Property Name="ParameterName" Value="Spinning" /&gt;
///   &lt;/Properties&gt;
/// &lt;/Component&gt;
/// </code>
/// </summary>
public class AnimatorBoolKeyComponent : EntityComponent
{
    /// <summary>The key that toggles the parameter. Defaults to Space.</summary>
    public Keys TriggerKey { get; set; } = Keys.Space;

    /// <summary>The name of the bool parameter on the owning entity's AnimatorComponent.</summary>
    public string ParameterName { get; set; } = string.Empty;

    private bool _value;

    private EventHandler<KeyboardEventArgs>? _onKeyReleased;

    /// <inheritdoc />
    public override void OnAttach()
    {
        _onKeyReleased = (_, args) => HandleKey(args.Key);
        Input.Keyboard.KeyReleased += _onKeyReleased;
    }

    /// <inheritdoc />
    public override void OnDetach()
    {
        if (_onKeyReleased != null)
            Input.Keyboard.KeyReleased -= _onKeyReleased;
        _onKeyReleased = null;
    }

    /// <summary>
    /// Handles a key release: toggles <see cref="ParameterName"/> on the owner's
    /// AnimatorComponent when the key matches <see cref="TriggerKey"/>.
    /// Exposed publicly so it can be invoked directly (e.g. from tests).
    /// </summary>
    public void HandleKey(Keys key)
    {
        if (key != TriggerKey) return;
        Toggle();
    }

    /// <summary>Flips the tracked value and applies it to the owner.</summary>
    public void Toggle()
    {
        _value = !_value;
        ApplyBool(_value);
    }

    /// <summary>
    /// Applies the value to the owning entity's AnimatorComponent. Virtual so unit tests can
    /// observe the toggle without a live animator.
    /// </summary>
    protected virtual void ApplyBool(bool value)
    {
        Owner?.GetComponent<AnimatorComponent>()?.SetBool(ParameterName, value);
    }
}
