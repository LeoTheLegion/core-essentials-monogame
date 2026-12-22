using System;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using Microsoft.Xna.Framework;

namespace CoreEssentials.Playground.Components;

/// <summary>
/// Adds "Previous" and "Next" buttons that walk the manifest's ordered
/// <c>&lt;GameScenes&gt;</c> list via <c>SceneManager.PreviousScene()</c> /
/// <c>SceneManager.NextScene()</c>. The component builds its own screen-space
/// canvas child on attach — two anchored <see cref="ButtonComponent"/> hosts pinned
/// to the bottom-left / bottom-right corners.
/// <para>
/// Declared once, in the loading scene (<c>Scenes/loading.xml</c>), on an inert shell
/// entity tagged <c>persist</c> — every scene load goes through the loading screen,
/// so <see cref="CoreEssentials.Scenes.SceneManager"/> carries persistent entities
/// into every target scene, including a direct <c>--scene</c> launch. The buttons
/// therefore appear in every scene without being declared in each one:
/// <code>
/// &lt;EntityDefinition Type="...GameObjectEntity" Id="navButtons"&gt;
///   &lt;Tags&gt;&lt;Tag Name="persist" /&gt;&lt;/Tags&gt;
///   &lt;Components&gt;&lt;Component Type="NavigationButtonsComponent" /&gt;&lt;/Components&gt;
/// &lt;/EntityDefinition&gt;
/// </code>
/// </para>
/// Navigation is clamped by the <see cref="CoreEssentials.Scenes.SceneManager"/>:
/// Previous on the first scene and Next on the last scene are no-ops.
/// </summary>
public class NavigationButtonsComponent : EntityComponent
{
    /// <summary>Gets or sets the text on the previous-scene button. Defaults to "&lt; Previous".</summary>
    public string PreviousText { get; set; } = "< Previous";

    /// <summary>Gets or sets the text on the next-scene button. Defaults to "Next &gt;".</summary>
    public string NextText { get; set; } = "Next >";

    /// <summary>Gets or sets the <c>.spritefont</c> asset used to render both button labels.</summary>
    public string FontAsset { get; set; } = "Fonts/base";

    /// <summary>Gets or sets the background tint drawn behind both buttons.</summary>
    public Color BackgroundTint { get; set; } = new Color(40, 40, 40, 200);

    private Entity? _navRoot;
    private ButtonComponent? _previousButton;
    private ButtonComponent? _nextButton;

    /// <inheritdoc />
    public override void OnAttach()
    {
        if (Owner == null)
            return;

        // The buttons need a screen-space canvas ancestor; give this component's
        // own child the canvas so the component works on any scene, canvas or not.
        _navRoot = new GameObjectEntity();
        _navRoot.AddComponent(new CanvasComponent(isScreenSpace: true));
        Owner.AddChild(_navRoot);

        _previousButton = CreateButtonHost(_navRoot, AnchorPreset.BottomLeft, PreviousText, PreviousScene);
        _nextButton = CreateButtonHost(_navRoot, AnchorPreset.BottomRight, NextText, NextScene);

        // Children created here (after the scene's subtree build) are not in the
        // system's flat entity list, so Update/Render would never reach them.
        // Adopt the whole subtree so the buttons update, anchor, and draw.
        EntitySystem?.AdoptEntity(_navRoot);
    }

    /// <inheritdoc />
    public override void OnDetach()
    {
        if (_previousButton != null)
        {
            _previousButton.Clicked -= PreviousScene;
            _previousButton = null;
        }
        if (_nextButton != null)
        {
            _nextButton.Clicked -= NextScene;
            _nextButton = null;
        }

        if (_navRoot != null)
        {
            EntitySystem?.DetachEntity(_navRoot);
            if (Owner != null)
                Owner.RemoveChild(_navRoot);
        }

        _navRoot = null;
    }

    private ButtonComponent? CreateButtonHost(Entity navRoot, AnchorPreset preset, string label, Action onClick)
    {
        var host = new GameObjectEntity();
        navRoot.AddChild(host);

        var button = new ButtonComponent(label)
        {
            FontAsset = FontAsset,
            BackgroundTint = BackgroundTint,
        };
        host.AddComponent(button);
        button.Clicked += onClick;

        // The anchor places the host at the corner point and ButtonComponent draws
        // at the host's position (margin + Left/Top alignment offset = position),
        // so the anchor is pulled back by the button's padded background size on the
        // first Update once the font has resolved: the plate hugs the corner instead
        // of overflowing past the screen edge.
        host.AddComponent(new AnchorComponent(preset, Vector2.Zero));
        _pendingOffsets.Add((host.GetComponent<AnchorComponent>()!, preset, button));
        return button;
    }

    private readonly List<(AnchorComponent Anchor, AnchorPreset Preset, ButtonComponent Button)> _pendingOffsets = new();

    /// <inheritdoc />
    public override void Update(GameTime gameTime)
    {
        for (int i = _pendingOffsets.Count - 1; i >= 0; i--)
        {
            var (anchor, preset, button) = _pendingOffsets[i];
            if (button.MeasuredSize == Vector2.Zero)
                continue;

            // Pull back by the padded background size plus a small inset so the
            // plates sit fully inside the viewport instead of flush with its edge.
            const float inset = 8f;
            var size = button.BackgroundSize;
            anchor.Offset = new Vector2(
                preset is AnchorPreset.TopRight or AnchorPreset.MiddleRight or AnchorPreset.BottomRight ? -(size.X + inset) : inset,
                preset is AnchorPreset.BottomLeft or AnchorPreset.BottomRight or AnchorPreset.BottomCenter ? -(size.Y + inset) : inset);
            _pendingOffsets.RemoveAt(i);
        }
    }

    /// <summary>Navigates to the previous scene in the manifest. Virtual so unit tests can observe it without a live SceneManager.</summary>
    protected virtual void PreviousScene() => Game?.SceneManager.PreviousScene();

    /// <summary>Navigates to the next scene in the manifest. Virtual so unit tests can observe it without a live SceneManager.</summary>
    protected virtual void NextScene() => Game?.SceneManager.NextScene();
}
