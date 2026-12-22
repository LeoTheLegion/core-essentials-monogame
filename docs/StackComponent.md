# StackComponent

Lays out child entities in a single row or column. Every update positions each
visible child's `LocalPosition` along the stack axis, starting at `Padding` from
the owning entity's edge and advancing by the child's extent plus `Spacing`.
Children are laid out in `Entity.Children` order; inactive children and children
whose GUI component is invisible are skipped and do not consume space.

Namespace: `CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn`

## Parameters

| Member | Type | Default | Description |
|---|---|---|---|
| `Padding` | `float` | `16` | Inset in pixels from the owning entity's edge. |
| `Spacing` | `float` | `12` | Gap in pixels between consecutive children. |
| `Horizontal` | `bool` | `false` | `true` stacks left to right; `false` stacks top to bottom. |

A child's extent comes from a sibling `PanelComponent`, `LabelComponent` or
`ButtonComponent` when present, falling back to `Entity.GetSize()`.

## Example

```csharp
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

// Vertical stack of panels, 10px inset, 5px between children
var root = new Entity();
var stack = root.AddComponent(new StackComponent { Padding = 10, Spacing = 5 });

var first = new Entity();
first.AddComponent(new PanelComponent { Width = 100, Height = 20 });
root.AddChild(first);

var second = new Entity();
second.AddComponent(new PanelComponent { Width = 100, Height = 30 });
root.AddChild(second);

// Horizontal variant: set Horizontal = true to stack left to right.
```

XML scene files can declare it the same way as other components:

```xml
<EntityDefinition Type="Entity" Id="stack">
    <Components>
        <Component Type="StackComponent">
            <Properties>
                <Property Name="Padding" Value="10" />
                <Property Name="Spacing" Value="5" />
                <Property Name="Horizontal" Value="false" />
            </Properties>
        </Component>
    </Components>
</EntityDefinition>
```
