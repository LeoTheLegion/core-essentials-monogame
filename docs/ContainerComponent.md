# ContainerComponent

Groups show/hide for a panel-like subtree. Attach it to a parent entity and toggling
visibility activates or deactivates the whole subtree via `Entity.SetActive`.

Namespace: `CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn`

## Parameters

| Member | Type | Default | Description |
|---|---|---|---|
| `Visible` | `bool` | `true` | Whether the container and its subtree are shown. Safe to set before or after attach; a value set before attach is applied on attach. |
| `Show()` | — | — | Shows the container and its subtree (`Visible = true`). |
| `Hide()` | — | — | Hides the container and its subtree (`Visible = false`). |

## Example

```csharp
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

// Panel root with a label and button as children
var panel = new Entity();
var container = panel.AddComponent<ContainerComponent>();
panel.AddChild(new Entity().AddComponent<LabelComponent>("Hello"));
panel.AddChild(new Entity().AddComponent<ButtonComponent>("OK"));

// Hide/show the whole panel at once
container.Hide();
container.Show();
container.Visible = false;
```

XML scene files can declare it the same way as other components:

```xml
<EntityDefinition Type="Entity" Id="panel">
    <Components>
        <Component Type="ContainerComponent">
            <Properties>
                <Property Name="Visible" Value="false" />
            </Properties>
        </Component>
    </Components>
</EntityDefinition>
```
