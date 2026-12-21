using Microsoft.Xna.Framework;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Marks an entity as the root of a UI subtree — the owning entity *is* the canvas.
/// GUI components (<see cref="LabelComponent"/>, <see cref="ButtonComponent"/>) find
/// the nearest canvas by walking up their parent chain and align against its rect.
/// Screen-space canvases draw in the identity-matrix pass after world entities;
/// world-space canvases draw through the normal camera-transformed passes.
/// </summary>
/// <remarks>
/// Because <c>Entity</c> destroys its children recursively, a single root
/// <see cref="CanvasComponent"/> covers an entire HUD subtree. Position, rotation
/// and scale come from the owning entity's transform, so a canvas moves and
/// scales exactly like any other entity.
/// </remarks>
public class CanvasComponent : EntityComponent
{
    /// <summary>
    /// Gets or sets whether the canvas renders in screen space (true) or world
    /// space (false). Setting it at runtime flips the space on the next draw;
    /// XML scene files can declare world-space canvases via a <c>Property</c>
    /// element.
    /// </summary>
    public bool IsScreenSpace { get; set; } = true;

    /// <summary>
    /// Gets or sets the canvas width. For world-space canvases this is the size of
    /// the anchored rectangle in world units (see <c>AnchorComponent</c>). Ignored
    /// for screen-space canvases, whose rect is the game viewport.
    /// </summary>
    public float Width { get; set; }

    /// <summary>
    /// Gets or sets the canvas height. For world-space canvases this is the size of
    /// the anchored rectangle in world units (see <c>AnchorComponent</c>). Ignored
    /// for screen-space canvases, whose rect is the game viewport.
    /// </summary>
    public float Height { get; set; }

    /// <summary>Initializes a new instance of the <see cref="CanvasComponent"/> class with a screen-space canvas. Required so prefab/scene instantiation — which creates components via a parameterless constructor — can build this component.</summary>
    public CanvasComponent()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CanvasComponent"/> class.</summary>
    /// <param name="isScreenSpace">If true the canvas renders in screen space; if false it renders
    /// in world space and follows the owning entity's position relative to the main camera.</param>
    public CanvasComponent(bool isScreenSpace)
    {
        IsScreenSpace = isScreenSpace;
    }

    /// <summary>
    /// Gets the effective canvas rectangle size used to align child GUI components.
    /// A screen-space canvas reports the game viewport (its rect is the screen),
    /// falling back to an explicit <see cref="Width"/>/<see cref="Height"/> when no
    /// game is attached (e.g. device-free tests). A world-space canvas reports its
    /// explicit <see cref="Width"/>/<see cref="Height"/>, falling back to the
    /// viewport when unset.
    /// </summary>
    public (float Width, float Height) GetCanvasSize()
    {
        // Logical render resolution, not the window size: GUI draws into the logical target.
        var logical = Game?.RenderResolution;
        var width = Width;
        var height = Height;

        if (IsScreenSpace && logical != null)
            return (logical.Value.X, logical.Value.Y);

        if ((width <= 0 || height <= 0) && logical != null)
        {
            if (width <= 0) width = logical.Value.X;
            if (height <= 0) height = logical.Value.Y;
        }

        return (width, height);
    }

    /// <summary>
    /// Finds the nearest <see cref="CanvasComponent"/> for the given entity by walking up its parent
    /// chain (the entity itself first, then each ancestor). Returns null when no canvas is found.
    /// </summary>
    /// <param name="entity">The entity to resolve a canvas for.</param>
    /// <returns>The nearest <see cref="CanvasComponent"/>, or null if none exists in the hierarchy.</returns>
    public static CanvasComponent? FindCanvas(Entity? entity)
    {
        var current = entity;
        while (current != null)
        {
            if (current.TryGetComponent<CanvasComponent>(out var canvasComponent))
                return canvasComponent;

            current = current.Parent;
        }

        return null;
    }

    /// <summary>
    /// Finds the nearest <see cref="CanvasComponent"/> for the given entity, throwing a descriptive
    /// exception when none is found. This is the version GUI components use, so a missing canvas
    /// surfaces as a clear error instead of silently doing nothing.
    /// </summary>
    /// <param name="entity">The entity to resolve a canvas for.</param>
    /// <returns>The nearest <see cref="CanvasComponent"/>.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no <see cref="CanvasComponent"/> exists
    /// anywhere in the entity's hierarchy.</exception>
    public static CanvasComponent RequireCanvas(Entity? entity)
    {
        var canvas = FindCanvas(entity);
        if (canvas == null)
            throw new InvalidOperationException(
                $"No CanvasComponent found for the given entity or any of its ancestors. " +
                "Add a CanvasComponent to this entity or one of its parents before attaching GUI components.");

        return canvas;
    }
}
