using System;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Playground.Components;

/// <summary>
/// Demo component for the SendMessage scene: renders a short label at the owner's position and
/// reacts to scene-wide broadcasts. Attached to plain GameObjectEntity instances, proving that
/// behavior lives on components while the entity stays a behavior-free shell (Unity-style).
/// </summary>
public class PingReceiverComponent : EntityComponent, IDrawableComponent, IScreenSpaceText
{
    private FontStashGuiFont? _fontStash;
    private SpriteFont? _spriteFont;
    private int _pingCount;

    /// <summary>Raised once on the first update — the prefab template's &lt;Bind&gt; wires this to <see cref="OnSpawned"/>.</summary>
    public event Action? Spawned;

    private bool _spawnSignalSent;

    /// <summary>The label text rendered at the owner's position.</summary>
    public string Label { get; set; } = "ping";

    /// <summary>The color used to render the label.</summary>
    public Color Color { get; set; } = Color.Cyan;

    /// <summary>When true, draws in the screen-space GUI pass (native window resolution) instead of world space.</summary>
    public bool IsScreenSpace { get; set; }

    /// <summary>Window pixels per logical pixel for the current UI transform; 1 when unknown.</summary>
    public float UiScale { get; set; } = 1f;

    public override void OnAttach()
    {
        base.OnAttach();
        _fontStash = GuiFontResolver.TryResolveFontStash("Fonts/base", LogicalFontSize);
        _spriteFont ??= GuiFontResolver.ResolveSpriteFont("Fonts/base");
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (!_spawnSignalSent)
        {
            _spawnSignalSent = true;
            Spawned?.Invoke();
        }
    }

    /// <summary>Scene-wide message handler — fires for every "OnPing" broadcast.</summary>
    public void OnPing()
    {
        _pingCount++;
        Label = $"[{_pingCount}]";
    }

    /// <summary>Handler wired by the prefab template's &lt;Bind Event="Spawned" Command="OnSpawned" /&gt; — turns the label green.</summary>
    public void OnSpawned()
    {
        Color = Color.LightGreen;
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (Owner == null || (_fontStash == null && _spriteFont == null)) return;

        var size = _fontStash?.MeasureString(Label) ?? _spriteFont!.MeasureString(Label);
        var position = Owner.Position - size / 2f;
        if (_fontStash != null)
            _fontStash.Draw(new SpriteBatchGuiDrawTarget(spriteBatch), Label, position, Color, 0f, Vector2.One, IsScreenSpace ? UiScale : 1f);
        else
            spriteBatch.DrawString(_spriteFont!, Label, position, Color);
    }

    /// <summary>Logical font size (pixels) used when rendering from a TTF via FontStashSharp.</summary>
    public float LogicalFontSize { get; set; } = 16f;
}
