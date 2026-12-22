using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CoreEssentials.Assets;
using CoreEssentials.Camera;
using CoreEssentials.Debugging;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Spatial;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Serialization;
using CoreEssentials.Coroutines;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;

/// <summary>
/// Manages game entities in an object-oriented architecture.
/// Handles the creation, updating, rendering, and destruction of entities.
/// </summary>
public class EntitySystem : GameSystem, IUpdateGameSystem, IDrawGameSystem, IFixedUpdateGameSystem, IPausableGameSystem, IDisposable
{
    /// <summary>
    /// The list of all entities managed by this system.
    /// </summary>
    private readonly List<Entity> _entities = new();

    /// <summary>
    /// Monotonic counter used to assign each registered entity a unique, increasing sort sequence.
    /// This provides a stable tie-breaker so entities sharing a sort value keep a deterministic order.
    /// </summary>
    private int _nextSortSequence;

    /// <summary>
    /// True when the entity list needs re-sorting (an entity was added or a sort value changed).
    /// Keeps per-frame sorting to a no-op on steady-state frames: removing entities from an already-sorted
    /// list leaves survivors still sorted, so only additions and sort-value changes set this flag.
    /// </summary>
    private bool _sortDirty;

    /// <summary>
    /// Dictionary for O(1) tag-based entity lookups.
    /// Maps tag names to lists of entities with that tag.
    /// </summary>
    private readonly Dictionary<string, List<Entity>> _tagIndex = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Dictionary for O(1) ID-based entity lookups.
    /// Maps entity IDs to entities.
    /// </summary>
    private readonly Dictionary<string, Entity> _idIndex = new Dictionary<string, Entity>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Dictionary of entity pools, keyed by type name.
    /// </summary>
    private readonly Dictionary<Type, object> _pools = new();

    /// <summary>
    /// Cache of registered prefabs for fast instantiation.
    /// Maps prefab names to their corresponding blueprints.
    /// </summary>
    private readonly Dictionary<string, Prefab> _prefabs = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The spatial grid for fast spatial queries.
    /// </summary>
    private SpatialGrid? _spatialGrid;

    /// <summary>
    /// Dictionary of pending spawns keyed by unique spawn ID for cancellation support.
    /// Maps spawn IDs to the scheduled spawn action.
    /// </summary>
    private readonly Dictionary<Guid, Action> _pendingSpawns = new();

    /// <summary>
    /// Gets or sets whether spatial partitioning is enabled.
    /// When enabled, entities are automatically tracked in the spatial grid for fast spatial queries.
    /// </summary>
    public bool SpatialPartitioningEnabled { get; set; } = true;

    /// <summary>
    /// Gets the cell size used by the spatial grid (default: 100).
    /// </summary>
    public float SpatialCellSize { get; set; } = 100f;

    /// <summary>
    /// Gets or sets whether debug mode is enabled.
    /// When enabled, debug overlays are rendered after entity drawing.
    /// </summary>
    public bool DebugMode { get; set; }

    /// <summary>
    /// Gets the debug configuration for controlling which overlays are displayed.
    /// </summary>
    public DebugConfig DebugConfig { get; } = new DebugConfig();

    /// <summary>
    /// Gets or sets the optional font asset used for rendering text debug overlays.
    /// If null, text overlays (IDs, tags) will be skipped.
    /// </summary>
    public FontAsset? DebugFont { get; set; }

    private EntityDebugDraw? _debugDraw;

    /// <summary>
    /// Gets the entity debug draw helper (lazy-initialized when debug mode is enabled).
    /// </summary>
    private EntityDebugDraw DebugDraw => _debugDraw ??= new EntityDebugDraw(DebugConfig);

    /// <summary>
    /// Initializes a new instance of the EntitySystem class.
    /// </summary>
    public EntitySystem()
    {
    }

    /// <summary>
    /// Updates all active entities and removes destroyed entities.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    public void Update(GameTime gameTime)
    {
        if (_sortDirty)
        {
            SortEntities();
            _sortDirty = false;
        }
        UpdateActiveEntities(gameTime);
        UpdateLateActiveEntities(gameTime);
        UpdateSpatialGridPositions();
        RemoveDestroyedEntities();
    }

    /// <summary>
    /// Updates all active entities.
    /// </summary>
    private void UpdateActiveEntities(GameTime gameTime)
    {
        for (int i = 0; i < _entities.Count; i++)
        {
            Entity entity = _entities[i];
            if (entity.GetActive())
                entity.Update(gameTime);
        }
    }

    /// <summary>
    /// Updates all active entities on the fixed timestep, calling <see cref="Entity.OnFixedUpdate"/>.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    public void FixedUpdate(GameTime gameTime)
    {
        for (int i = 0; i < _entities.Count; i++)
        {
            Entity entity = _entities[i];
            if (entity.GetActive())
                entity.OnFixedUpdate(gameTime);
        }
    }

    /// <summary>
    /// Updates all active entities' late-update hook, calling <see cref="Entity.OnLateUpdate"/>.
    /// Runs after the regular update pass so late-update logic sees the final state of the frame.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    private void UpdateLateActiveEntities(GameTime gameTime)
    {
        for (int i = 0; i < _entities.Count; i++)
        {
            Entity entity = _entities[i];
            if (entity.GetActive())
                entity.OnLateUpdate(gameTime);
        }
    }

    /// <summary>
    /// Called app-wide when the application is paused or resumed (e.g. window loses/regains focus).
    /// Forwards the call to <see cref="Entity.OnApplicationPause"/> on every active entity.
    /// </summary>
    /// <param name="paused">True when the application is being paused, false when resuming.</param>
    public void OnApplicationPause(bool paused)
    {
        for (int i = 0; i < _entities.Count; i++)
        {
            Entity entity = _entities[i];
            if (entity.GetActive())
                entity.OnApplicationPause(paused);
        }
    }

    /// <summary>
    /// Auto-updates spatial grid positions for entities that have moved.
    /// </summary>
    private void UpdateSpatialGridPositions()
    {
        if (!SpatialPartitioningEnabled || _spatialGrid == null)
            return;

        for (int i = 0; i < _entities.Count; i++)
        {
            Entity entity = _entities[i];
            if (entity.GetActive())
                _spatialGrid.UpdatePosition(entity);
        }
    }

    /// <summary>
    /// Removes destroyed entities from the system, cleaning up indexes and calling OnDestroy.
    /// </summary>
    private void RemoveDestroyedEntities()
    {
        for (int i = _entities.Count - 1; i >= 0; i--)
        {
            if (!_entities[i].Destroyed)
                continue;

            var destroyedEntity = _entities[i];
            HandlePendingRespawn(destroyedEntity);
            UpdateTagIndexForEntity(destroyedEntity, false);
            UpdateIdIndexForEntity(destroyedEntity, false);
            UpdateSpatialGridForEntity(destroyedEntity, false);
            destroyedEntity.OnDestroy();
            _entities.RemoveAt(i);
        }
    }

    /// <summary>
    /// Checks for and handles pending respawn for a destroyed entity.
    /// </summary>
    private void HandlePendingRespawn(Entity destroyedEntity)
    {
        if (!destroyedEntity.HasPendingRespawn)
            return;

        Type entityType = destroyedEntity.GetType();
        Vector2 respawnPos = destroyedEntity._respawnPosition ?? Vector2.Zero;
        TimeSpan respawnDelay = destroyedEntity._respawnDelay ?? TimeSpan.Zero;
        CoroutineManager.StartCoroutine(RespawnRoutine(entityType, respawnPos, respawnDelay));
    }

    /// <summary>
    /// Renders all active entities using z-aware texture batching.
    /// Entities are grouped by z-layer first, then by texture within each layer,
    /// to minimize SpriteBatch begin/end calls while preserving correct render order.
    /// Layers are rendered back-to-front (low to high z-layer); within each layer,
    /// entities sharing a texture are batched together and maintain their sort order.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    /// <param name="spriteBatch">The SpriteBatch used for drawing entities.</param>
    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        RenderEntities(new SpriteBatchDrawTarget(spriteBatch));
        ResetTextureDirtyFlags();

        // Render debug overlays on top of everything
        if (DebugMode)
        {
            DrawDebugOverlays(spriteBatch);
        }
    }

    /// <summary>
    /// Draws every active entity that lives under a screen-space <see cref="Components.BuiltIn.CanvasComponent"/>
    /// (including the canvas owner itself) in registration order, in its own identity-matrix
    /// batch. GUI components compute screen-space positions themselves, so they must not
    /// pass through the camera-transformed world passes. This is a separate pass from
    /// <see cref="Draw(GameTime, SpriteBatch)"/> on purpose: <see cref="CoreEssentials.MainGame"/>
    /// invokes it <em>after</em> the render pipeline's post passes, so full-screen overlays
    /// (vignettes, color grades) dim the world but never the HUD.
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch used to draw the GUI.</param>
    /// <param name="transform">Optional transform mapping logical GUI coordinates to the backbuffer.</param>
    public void DrawScreenSpaceGui(SpriteBatch spriteBatch, Matrix? transform = null)
        => DrawScreenSpaceGui(new SpriteBatchDrawTarget(spriteBatch), transform);

    /// <summary>
    /// Device-free seam behind <see cref="DrawScreenSpaceGui(SpriteBatch, Matrix?)"/>: renders the
    /// screen-space GUI into the given target so tests can assert batching and which
    /// entities participate without a graphics device.
    /// </summary>
    /// <param name="target">The draw target to render the GUI into.</param>
    /// <param name="transform">Optional transform mapping logical GUI coordinates to the backbuffer.</param>
    internal void DrawScreenSpaceGui(IEntityDrawTarget target, Matrix? transform = null)
    {
        var guiEntities = new List<Entity>();
        for (int i = 0; i < _entities.Count; i++)
        {
            var entity = _entities[i];
            if (entity.GetActive() && (IsScreenSpaceGuiEntity(entity) || IsScreenSpaceTextEntity(entity)))
                guiEntities.Add(entity);
        }

        if (guiEntities.Count == 0)
            return;

        // UI scale = the transform's X scale (window pixels per logical pixel); used to
        // rasterize FontStashSharp text at window resolution.
        float uiScale = transform?.M11 ?? 1f;
        foreach (var entity in guiEntities)
            SetUiScale(entity, uiScale);

        target.Begin(null, transform);
        foreach (var entity in guiEntities)
            target.DrawEntity(entity);
        target.End();
    }

    /// <summary>True when the entity carries a screen-space text component.</summary>
    internal static bool IsScreenSpaceTextEntity(Entity entity)
    {
        foreach (var component in entity.Components)
        {
            if (component is Components.IScreenSpaceText { IsScreenSpace: true })
                return true;
        }

        return false;
    }

    private static void SetUiScale(Entity entity, float uiScale)
    {
        foreach (var component in entity.Components)
        {
            switch (component)
            {
                case Components.BuiltIn.LabelComponent label: label.UiScale = uiScale; break;
                case Components.BuiltIn.ButtonComponent button: button.UiScale = uiScale; break;
                case Components.IScreenSpaceText screenSpaceText: screenSpaceText.UiScale = uiScale; break;
            }
        }
    }

    /// <summary>
    /// True when the entity itself owns a screen-space <see cref="Components.BuiltIn.CanvasComponent"/>
    /// or any ancestor does — i.e. the entity belongs to a screen-space GUI subtree.
    /// </summary>
    internal static bool IsScreenSpaceGuiEntity(Entity entity)
    {
        var current = entity;
        while (current != null)
        {
            if (current.TryGetComponent<Components.BuiltIn.CanvasComponent>(out var canvas)
                && canvas != null && canvas.IsScreenSpace)
                return true;

            current = current.Parent;
        }

        return false;
    }

    /// <summary>
    /// Groups, partitions, and renders every active entity through <paramref name="target"/>. This is the
    /// device-free seam: production passes a <see cref="SpriteBatchDrawTarget"/> wrapping the real
    /// SpriteBatch; tests pass a recording fake so the grouping / effect-partition / Begin-End logic can be
    /// asserted without a graphics device. Debug overlays are intentionally NOT part of this method — they
    /// remain device-bound and opt-in via <see cref="DebugMode"/> (see <see cref="Draw(GameTime, SpriteBatch)"/>).
    /// </summary>
    internal void RenderEntities(IEntityDrawTarget target)
    {
        var (zLayers, noTextureEntities) = GroupEntitiesByZLayer();
        RenderNoTextureEntities(noTextureEntities, target);
        RenderZLayers(zLayers, target);
    }

    /// <summary>
    /// Groups active entities by z-layer and, within each layer, by texture asset
    /// for efficient batched rendering. Layers are returned in ascending order
    /// (back-to-front) so they can be rendered in the correct sequence.
    /// </summary>
    internal (List<KeyValuePair<int, Dictionary<Texture2DAsset, List<Entity>>>> zLayers, List<Entity> noTextureEntities) GroupEntitiesByZLayer()
    {
        var layerMap = new SortedDictionary<int, Dictionary<Texture2DAsset, List<Entity>>>();
        var noTextureEntities = new List<Entity>();

        for (int i = 0; i < _entities.Count; i++)
        {
            var entity = _entities[i];
            if (!entity.GetActive())
                continue;

            // Screen-space GUI entities draw in the identity-matrix pass (see
            // DrawScreenSpaceGui), never through the camera-transformed world passes.
            if (IsScreenSpaceGuiEntity(entity) || IsScreenSpaceTextEntity(entity))
                continue;

            var texture = entity.BatchTexture;
            if (texture == null)
            {
                noTextureEntities.Add(entity);
                continue;
            }

            int layer = entity.GetZLayer();
            if (!layerMap.TryGetValue(layer, out var textureGroups))
            {
                textureGroups = new Dictionary<Texture2DAsset, List<Entity>>();
                layerMap[layer] = textureGroups;
            }

            if (!textureGroups.ContainsKey(texture))
                textureGroups[texture] = new List<Entity>();
            textureGroups[texture].Add(entity);
        }

        var zLayers = new List<KeyValuePair<int, Dictionary<Texture2DAsset, List<Entity>>>>();
        foreach (var layer in layerMap)
            zLayers.Add(layer);

        return (zLayers, noTextureEntities);
    }

    /// <summary>
    /// Renders entities that don't have an associated texture. Entities are partitioned by their
    /// effective <see cref="Effect"/> so each distinct shader gets its own SpriteBatch Begin/End; when
    /// no entity has an effect this is a single Begin(null)/End, identical to the previous behavior.
    /// </summary>
    private static void RenderNoTextureEntities(List<Entity> noTextureEntities, IEntityDrawTarget target)
    {
        if (noTextureEntities.Count == 0)
            return;

        var cameraView = GetCameraViewMatrix();
        RenderEffectRuns(PartitionByEffect(noTextureEntities), target, cameraView);
    }

    /// <summary>
    /// Renders each z-layer back-to-front (low to high). Within a layer, each texture
    /// group is rendered with a single SpriteBatch begin/end pair, preserving batching
    /// while maintaining correct interleaving of textures across z-layers.
    /// </summary>
    private static void RenderZLayers(List<KeyValuePair<int, Dictionary<Texture2DAsset, List<Entity>>>> zLayers, IEntityDrawTarget target)
    {
        if (zLayers.Count == 0)
            return;

        var cameraView = GetCameraViewMatrix();

        foreach (var layer in zLayers)
        {
            foreach (var textureGroup in layer.Value)
            {
                RenderEffectRuns(PartitionByEffect(textureGroup.Value), target, cameraView);
            }
        }
    }

    /// <summary>
    /// Partitions a render-order-preserving list of entities into contiguous runs that share the same
    /// effective <see cref="Effect"/>. MonoGame applies an effect at <c>SpriteBatch.Begin</c> (not per
    /// draw), so each run must be drawn in its own Begin/End with that effect. Entities with no effect
    /// form a null-effect run and keep the default batch — when every entity is null-effect this yields
    /// exactly one run, i.e. a single Begin(null)/End, which is byte-for-byte the previous behavior.
    /// </summary>
    internal static List<(Effect? Effect, string Signature, List<Entity> Entities)> PartitionByEffect(List<Entity> entities)
    {
        var runs = new List<(Effect?, string, List<Entity>)>();

        for (int i = 0; i < entities.Count; i++)
        {
            // The shader lives entirely on the entity's ShaderComponent (effect + uniforms).
            var shader = entities[i].GetComponent<Components.BuiltIn.ShaderComponent>();
            var effect = shader?.EffectiveEffect;
            // Same effect AND same uniform values coalesce into one run; a different signature splits it.
            var signature = shader?.Signature ?? string.Empty;

            if (runs.Count > 0 && ReferenceEquals(runs[runs.Count - 1].Item1, effect) && runs[runs.Count - 1].Item2 == signature)
            {
                runs[runs.Count - 1].Item3.Add(entities[i]);
            }
            else
            {
                runs.Add((effect, signature, new List<Entity> { entities[i] }));
            }
        }

        return runs;
    }

    /// <summary>
    /// Draws each effect run in its own SpriteBatch Begin/End, applying the run's effect (null = the
    /// SpriteBatch default) and its shader uniforms. Entity order within and across runs is preserved.
    /// </summary>
    private static void RenderEffectRuns(List<(Effect? Effect, string Signature, List<Entity> Entities)> runs, IEntityDrawTarget target, Matrix? cameraView)
    {
        foreach (var run in runs)
        {
            if (run.Effect != null)
            {
                // Convention: when a per-sprite effect exposes a `Projection` matrix, keep it in sync with
                // the current screen-space projection so shader sprites land at the correct positions. A
                // no-op for effects without that parameter. Routed through the target so the device hop is
                // replaceable in tests.
                target.SyncProjection(run.Effect);

                // Apply this run's uniforms immediately before Begin so each run (even one sharing a cached
                // effect instance) writes its own values in sequence — the last-written-before-Begin wins.
                var source = run.Entities[0].GetComponent<Components.BuiltIn.ShaderComponent>();
                source?.ApplyTo(run.Effect);
            }

            target.Begin(run.Effect, cameraView);

            foreach (var entity in run.Entities)
            {
                target.DrawEntity(entity);
            }

            target.End();
        }
    }

    /// <summary>
    /// Gets the current camera view matrix or null if no camera is active.
    /// </summary>
    private static Matrix? GetCameraViewMatrix()
    {
        return Camera.Camera.MainCamera?.ViewMatrix;
    }

    /// <summary>
    /// Resets texture changed flags for all entities after rendering.
    /// </summary>
    private void ResetTextureDirtyFlags()
    {
        for (int i = 0; i < _entities.Count; i++)
        {
            _entities[i].BatchTextureDirty = false;
        }
    }

    /// <summary>
    /// Renders debug overlays for all active entities.
    /// Opens its own SpriteBatch scope since entity rendering batches are already closed.
    /// </summary>
    private void DrawDebugOverlays(SpriteBatch spriteBatch)
    {
        var activeEntities = new List<Entity>();
        for (int i = 0; i < _entities.Count; i++)
        {
            if (_entities[i].GetActive())
                activeEntities.Add(_entities[i]);
        }

        if (activeEntities.Count == 0)
            return;

        var camera = Camera.Camera.MainCamera;
        var hasCamera = camera != null;

        spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone,
            null,
            hasCamera ? camera!.ViewMatrix : null
        );

        DebugDraw.DrawOverlays(activeEntities, spriteBatch, DebugFont);

        spriteBatch.End();
    }

    /// <summary>
    /// Registers an entity with this system: sets its game-system reference, ensures it has a unique ID,
    /// assigns a monotonic sort sequence (stable tie-breaker for entities sharing a sort value), adds it to
    /// the managed list, and updates all lookup indexes. All entity-creation paths funnel through here so
    /// registration behavior stays consistent.
    /// </summary>
    /// <param name="entity">The entity to register.</param>
    private void RegisterEntity(Entity entity)
    {
        entity.SetGameSystem(this);
        entity.EnsureId();
        entity.SortSequence = _nextSortSequence++;
        _entities.Add(entity);
        _sortDirty = true;
        UpdateTagIndexForEntity(entity, true);
        UpdateIdIndexForEntity(entity, true);
        UpdateSpatialGridForEntity(entity, true);
    }

    /// <summary>
    /// Marks the entity list as needing a re-sort. Called by <see cref="Entity.SetSort"/> when a sort value
    /// changes, so the change takes effect on the next update even if no entities were added this frame.
    /// </summary>
    internal void MarkSortDirty()
    {
        _sortDirty = true;
    }

    /// <summary>
    /// Creates and initializes a new entity of the specified type.
    /// </summary>
    /// <param name="type">The Type of entity to create.</param>
    /// <param name="args">Constructor arguments for the entity.</param>
    /// <returns>The newly created entity.</returns>
    public Entity CreateEntity(Type type, params object[] args)
    {
        Console.WriteLine($"[EntitySystem] CreateEntity<{type.Name}>: instantiating...");
        object? instance = CreateInstanceWithOptionalParams(type, args);
        if (instance == null)
            throw new InvalidOperationException($"Failed to create entity of type {type}.");
        Entity entity = (Entity)instance;
        Console.WriteLine($"[EntitySystem]   Instantiated, setting up...");
        RegisterEntity(entity);
        entity.OnAwake();
        NotifyAwoken(entity);
        Console.WriteLine($"[EntitySystem]   Calling OnStart for {entity.GetType().Name}...");
        try
        {
            entity.OnStart();
            Console.WriteLine($"[EntitySystem]   OnStart completed for {entity.GetType().Name} (Id={entity.Id})");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EntitySystem]   ERROR in OnStart for {entity.GetType().Name}: {ex.GetType().Name}: {ex.Message}");
            Console.WriteLine($"[EntitySystem]   Stack: {ex.StackTrace?.Split('\n').Take(5).Aggregate((a, b) => a + "\n" + b)}");
            throw;
        }
        return entity;
    }

    /// <summary>
    /// Creates and initializes a new entity of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of entity to create.</typeparam>
    /// <param name="args">Constructor arguments for the entity.</param>
    /// <returns>The newly created entity.</returns>
    public T CreateEntity<T>(params object[] args) where T : Entity
    {
        return (T)CreateEntity(typeof(T), args);
    }

    /// <summary>
    /// Creates a new entity without calling OnStart(). Use when you need to configure the entity before initialization (e.g., templates).
    /// Call <see cref="Entity.OnStart"/> manually after configuration is complete.
    /// </summary>
    /// <param name="type">The Type of entity to create.</param>
    /// <param name="args">Constructor arguments for the entity.</param>
    /// <returns>The newly created entity (not yet started).</returns>
    public Entity CreateEntityUnstarted(Type type, params object[] args)
    {
        object? instance = CreateInstanceWithOptionalParams(type, args);
        if (instance == null)
            throw new InvalidOperationException($"Failed to create entity of type {type}.");
        Entity entity = (Entity)instance;
        RegisterEntity(entity);
        entity.OnAwake();
        NotifyAwoken(entity);
        return entity;
    }

    /// <summary>
    /// Instantiates <paramref name="type"/> with constructor resolution that supports optional parameters.
    /// Finds a public constructor whose required parameter count is at most <c>args.Length</c> and whose total
    /// parameter count is at least <c>args.Length</c>, then fills any omitted trailing arguments from their
    /// declared defaults. This mirrors how C# call sites fill optional parameters at compile time, so entities
    /// with optional-parameter constructors can be created with fewer arguments than the full signature.
    /// </summary>
    /// <param name="type">The type to instantiate.</param>
    /// <param name="args">Positional constructor arguments.</param>
    /// <returns>The newly created instance, or null if invocation produced no value.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no public constructor can accept the given
    /// arguments. The message lists all available constructors to aid diagnosis.</exception>
    private static object? CreateInstanceWithOptionalParams(Type type, object[] args)
    {
        var ctor = type.GetConstructors()
            .Where(c =>
            {
                var ps = c.GetParameters();
                int requiredCount = ps.Count(p => !p.IsOptional);
                return args.Length >= requiredCount && args.Length <= ps.Length;
            })
            // Prefer the tightest match: exact arity first, then fewest filled-in defaults.
            .OrderBy(c => c.GetParameters().Length)
            .FirstOrDefault();

        if (ctor == null)
            throw new InvalidOperationException(
                $"No matching constructor on {type.FullName} for {args.Length} argument(s). " +
                $"Available constructors: {DescribeConstructors(type)}");

        var ps = ctor.GetParameters();
        var fullArgs = new object?[ps.Length];
        for (int i = 0; i < ps.Length; i++)
            fullArgs[i] = i < args.Length ? args[i] : ps[i].DefaultValue;

        return ctor.Invoke(fullArgs);
    }

    /// <summary>
    /// Builds a human-readable list of the public constructors on a type, for error messages.
    /// </summary>
    private static string DescribeConstructors(Type type)
    {
        var ctors = type.GetConstructors();
        if (ctors.Length == 0)
            return "(none)";

        return string.Join(" | ", ctors.Select(c =>
        {
            var ps = c.GetParameters();
            string signature = string.Join(", ", ps.Select(p =>
                p.IsOptional ? $"{p.ParameterType.Name} {p.Name} (optional)" : $"{p.ParameterType.Name} {p.Name}"));
            return $"({signature})";
        }));
    }

    /// <summary>
    /// Creates and initializes a new pooled entity of the specified type.
    /// The entity will be recycled back to the pool when <see cref="ReleasePooled{T}"/> is called.
    /// </summary>
    /// <typeparam name="T">The type of pooled entity to create (must implement <see cref="Pooling.IPooledEntity"/>).</typeparam>
    /// <param name="position">The position to activate the entity at.</param>
    /// <param name="args">Constructor arguments for the entity (if not using default constructor).</param>
    /// <returns>The newly created pooled entity.</returns>
    public T CreatePooled<T>(Vector2 position = default, params object[] args) where T : Entity, Pooling.IPooledEntity, new()
    {
        var pool = GetOrCreatePool<T>();
        var entity = pool.Acquire(position);
        RegisterEntity(entity);
        entity.OnAwake();
        NotifyAwoken(entity);
        entity.OnStart();
        return entity;
    }

    /// <summary>
    /// Establishes the initial enabled state for an entity that has just awoken.
    /// If the entity is active, <see cref="Entity.OnEnable"/> is fired. This is called
    /// after <see cref="Entity.OnAwake"/> completes so the derived OnAwake body runs first,
    /// matching Unity's Awake -> OnEnable order.
    /// </summary>
    /// <param name="entity">The entity that has just awoken.</param>
    private static void NotifyAwoken(Entity entity)
    {
        if (entity.GetActive())
            entity.OnEnable();
    }

    /// <summary>
    /// Returns a pooled entity to the pool instead of destroying it.
    /// The entity becomes inactive and available for reuse.
    /// </summary>
    /// <typeparam name="T">The type of pooled entity to release.</typeparam>
    /// <param name="entity">The entity to release back to the pool.</param>
    public void ReleasePooled<T>(T entity) where T : Entity, Pooling.IPooledEntity, new()
    {
        if (entity == null)
            return;

        // Remove from entity list
        _entities.Remove(entity);
        UpdateTagIndexForEntity(entity, false);
        UpdateIdIndexForEntity(entity, false);
        UpdateSpatialGridForEntity(entity, false);

        // Return to pool
        var pool = GetOrCreatePool<T>();
        pool.Release(entity);
    }

    /// <summary>
    /// Gets or creates an entity pool for the specified type.
    /// </summary>
    /// <typeparam name="T">The type of pooled entity.</typeparam>
    /// <param name="initialCapacity">Initial pool capacity (default: 10).</param>
    /// <param name="maxSize">Maximum pool size (default: 100).</param>
    /// <returns>The entity pool for the specified type.</returns>
    public Pooling.EntityPool<T> GetOrCreatePool<T>(int initialCapacity = 10, int maxSize = 100) where T : Entity, Pooling.IPooledEntity, new()
    {
        var type = typeof(T);
        if (!_pools.TryGetValue(type, out var pool))
        {
            pool = new Pooling.EntityPool<T>(initialCapacity, maxSize);
            _pools[type] = pool;
        }
        return (Pooling.EntityPool<T>)pool;
    }

    /// <summary>
    /// Sorts entities based on their sort order.
    /// Entities with higher sort values are drawn first (further back in the scene). Ties are broken by
    /// registration order so the result is deterministic. Called from <see cref="Update"/> only when the
    /// list is dirty; exposed internally for tests to force a sort on demand.
    /// </summary>
    internal void SortEntities()
    {
        _entities.Sort(
            (x, y) =>
            {
                int c = y.GetSort().CompareTo(x.GetSort()); // higher sort values are drawn first (further back)
                return c != 0 ? c : x.SortSequence.CompareTo(y.SortSequence); // stable tie-break by registration order
            }
        );
    }

    /// <summary>
    /// Gets all entities managed by this system.
    /// </summary>
    /// <returns>The list of all entities.</returns>
    public List<Entity> GetEntities()
    {
        return _entities;
    }

    /// <summary>
    /// Sends a scene-wide message (Unity SendMessage style): every entity managed by this
    /// system, and each of their components, is searched for public instance methods named
    /// <paramref name="message"/> with zero or one parameter, and all matches are invoked.
    /// </summary>
    /// <remarks>
    /// Unlike the declarative &lt;Bind&gt; wiring (which walks a single entity's ancestor chain
    /// and stops at the first match), SendMessage reaches every matching handler in the whole
    /// scene — including entities spawned at runtime from templates. Handler exceptions are
    /// caught and logged so one bad handler cannot take down the game loop.
    /// </remarks>
    /// <param name="message">The name of the handler methods to invoke.</param>
    /// <param name="payload">Optional payload delivered to single-parameter handlers.</param>
    /// <returns>The number of handlers invoked.</returns>
    public int SendMessage(string message, object? payload = null)
    {
        if (string.IsNullOrWhiteSpace(message))
            return 0;

        var invoked = 0;

        // Snapshot so handlers that spawn/destroy entities mid-broadcast can't mutate the list.
        foreach (var root in _entities.ToList())
            InvokeMessageOnSubtree(root, message, payload, ref invoked);

        return invoked;
    }

    /// <summary>
    /// Depth-first visit of an entity and its whole child subtree, invoking matching
    /// handlers on the entity, each of its components, and every descendant — mirroring
    /// how the per-frame update loop reaches children through their roots.
    /// </summary>
    private static void InvokeMessageOnSubtree(Entity entity, string message, object? payload, ref int invoked)
    {
        InvokeMessageOn(entity, message, payload, ref invoked);
        foreach (var component in entity.Components)
            InvokeMessageOn(component, message, payload, ref invoked);

        // Snapshot children too: a handler may attach/detach children mid-broadcast.
        foreach (var child in entity.Children.ToList())
            InvokeMessageOnSubtree(child, message, payload, ref invoked);
    }

    private static void InvokeMessageOn(object target, string message, object? payload, ref int invoked)
    {
        var methods = target.GetType().GetMethods(
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Where(m => m.Name == message && !m.IsGenericMethodDefinition
                        && (m.GetParameters().Length == 0 || m.GetParameters().Length == 1))
            .ToList();

        foreach (var method in methods)
        {
            try
            {
                if (method.GetParameters().Length == 1)
                    method.Invoke(target, new[] { payload });
                else
                    method.Invoke(target, null);

                invoked++;
            }
            catch (Exception ex)
            {
                var cause = ex is System.Reflection.TargetInvocationException tie && tie.InnerException != null
                    ? tie.InnerException
                    : ex;
                Console.WriteLine($"[EntitySystem] SendMessage handler '{method.DeclaringType?.Name}.{message}' threw: {cause.Message}");
            }
        }
    }

    /// <summary>
    /// Gets all entities with the specified tag.
    /// </summary>
    /// <param name="tag">The tag to search for.</param>
    /// <returns>A list of entities with the specified tag.</returns>
    public List<Entity> GetEntitiesByTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return new List<Entity>();
        
        if (_tagIndex.TryGetValue(tag, out var entities))
            return new List<Entity>(entities);
        return new List<Entity>();
    }

    /// <summary>
    /// Finds the first entity with the specified tag.
    /// </summary>
    /// <param name="tag">The tag to search for.</param>
    /// <returns>The first entity with the tag, or null if not found.</returns>
    public Entity? FindByTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return null;
        
        if (_tagIndex.TryGetValue(tag, out var entities) && entities.Count > 0)
            return entities[0];
        return null;
    }

    /// <summary>
    /// Finds an entity by its unique ID.
    /// </summary>
    /// <param name="id">The unique identifier of the entity.</param>
    /// <returns>The entity with the specified ID, or null if not found.</returns>
    public Entity? FindById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        return _idIndex.TryGetValue(id, out var entity) ? entity : null;
    }

    /// <summary>
    /// Gets a snapshot of the current ID index for reference resolution.
    /// </summary>
    /// <returns>A dictionary mapping entity IDs to entities.</returns>
    public Dictionary<string, Entity> GetIdIndex() => new(_idIndex);

    /// <summary>
    /// Resolves all pending entity references after scene load.
    /// Iterates over all registered <see cref="Serialization.EntityReference"/> instances and resolves them against the ID index.
    /// </summary>
    /// <returns>The number of successfully resolved references.</returns>
    public int ResolveReferences()
    {
        var entitiesList = new Dictionary<string, Entity>(_idIndex);
        int resolved = 0;

        foreach (var entity in _entities)
        {
            if (entity is Serialization.IEntityReferenceHolder holder)
            {
                resolved += holder.ResolveReferences(entitiesList);
            }
        }

        return resolved;
    }

    /// <summary>
    /// Finds all active entities of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of entity to find.</typeparam>
    /// <returns>A list of all active entities of type T.</returns>
    public List<T> FindByType<T>() where T : Entity
    {
        var results = new List<T>();
        foreach (var entity in _entities)
        {
            if (entity is T typed && entity.GetActive())
                results.Add(typed);
        }
        return results;
    }

    /// <summary>
    /// Finds all active entities within the specified radius of a position.
    /// </summary>
    /// <param name="position">The center position to search around.</param>
    /// <param name="radius">The search radius.</param>
    /// <returns>A list of all active entities within the radius.</returns>
    public List<Entity> FindNearby(Vector2 position, float radius)
    {
        var squaredRadius = radius * radius;
        return _entities.Where(e => e.GetActive() && Vector2.DistanceSquared(e.Position, position) <= squaredRadius).ToList();
    }

    /// <summary>
    /// Finds all active entities of the specified type within the specified radius.
    /// </summary>
    /// <typeparam name="T">The type of entity to find.</typeparam>
    /// <param name="position">The center position to search around.</param>
    /// <param name="radius">The search radius.</param>
    /// <returns>A list of all active entities of type T within the radius.</returns>
    public List<T> FindNearby<T>(Vector2 position, float radius) where T : Entity
    {
        return FindNearby(position, radius).OfType<T>().ToList();
    }

    /// <summary>
    /// Finds all active entities within the specified rectangle.
    /// Uses spatial partitioning for fast queries when enabled.
    /// </summary>
    /// <param name="bounds">The rectangle to search within.</param>
    /// <returns>A list of all active entities within the bounds.</returns>
    public List<Entity> FindInBounds(Rectangle bounds)
    {
        if (SpatialPartitioningEnabled && _spatialGrid != null)
        {
            // Query(bounds) already guarantees containment in the bounds.
            return _spatialGrid.Query(bounds).Where(entity => entity.GetActive()).ToList();
        }

        // Fallback to linear search when spatial partitioning is disabled
        return _entities
            .Where(entity => entity.GetActive() && bounds.Contains((int)entity.Position.X, (int)entity.Position.Y))
            .ToList();
    }

    /// <summary>
    /// Finds the closest active entity to a position within the specified radius.
    /// Uses spatial partitioning for fast queries when enabled.
    /// </summary>
    /// <param name="position">The position to search around.</param>
    /// <param name="radius">The maximum search radius.</param>
    /// <returns>The closest entity, or null if no entity is found within the radius.</returns>
    public Entity? FindClosest(Vector2 position, float radius)
    {
        Entity? closest = null;
        var closestDistanceSquared = radius * radius;

        HashSet<Entity> candidates;

        if (SpatialPartitioningEnabled && _spatialGrid != null)
        {
            candidates = _spatialGrid.Query(position, radius);
        }
        else
        {
            // Fallback to linear search when spatial partitioning is disabled
            candidates = new HashSet<Entity>(_entities);
        }

        foreach (var entity in candidates)
        {
            if (!entity.GetActive())
                continue;

            var distanceSquared = Vector2.DistanceSquared(entity.Position, position);
            if (distanceSquared < closestDistanceSquared)
            {
                closest = entity;
                closestDistanceSquared = distanceSquared;
            }
        }

        return closest;
    }

    /// <summary>
    /// Removes a single entity from the system, cleaning up all indexes and calling OnDestroy.
    /// </summary>
    /// <param name="entity">The entity to remove.</param>
    public void RemoveEntity(Entity entity)
    {
        if (entity == null)
            return;

        UpdateTagIndexForEntity(entity, false);
        UpdateIdIndexForEntity(entity, false);
        UpdateSpatialGridForEntity(entity, false);
        entity.OnDestroy();
        _entities.Remove(entity);
    }

    /// <summary>
    /// Detaches an entity and its whole subtree from this system WITHOUT destroying them — the entities
    /// are removed from the managed list and all lookup indexes and their game-system reference is cleared,
    /// so they become inert. Used by the SceneManager to carry persistent entities across a scene transition;
    /// pair with <see cref="AdoptEntity"/> on the incoming system. Unlike <see cref="RemoveEntity"/>, no
    /// lifecycle hooks fire, so component state (e.g. a looping audio instance) is preserved.
    /// </summary>
    /// <param name="root">The top-level entity to detach; its descendants travel with it.</param>
    public void DetachEntity(Entity root)
    {
        if (root == null)
            return;

        foreach (var entity in CollectSubtree(root))
        {
            UpdateTagIndexForEntity(entity, false);
            UpdateIdIndexForEntity(entity, false);
            UpdateSpatialGridForEntity(entity, false);
            _entities.Remove(entity);
            entity.ClearGameSystem();
        }
    }

    /// <summary>
    /// Re-registers an already-started entity and its whole subtree into this system, restoring all lookup
    /// indexes and the game-system reference. It does NOT re-run Awake/Start — those already ran when the
    /// entity was first created — so it is the inverse of <see cref="DetachEntity"/> for carrying persistent
    /// entities across a scene transition.
    /// </summary>
    /// <param name="root">The top-level entity to adopt; its descendants travel with it.</param>
    public void AdoptEntity(Entity root)
    {
        if (root == null)
            return;

        foreach (var entity in CollectSubtree(root))
        {
            // Never register the same instance twice: a duplicate entry would update
            // (and draw) the entity twice per frame, double-firing button clicks.
            if (_entities.Contains(entity))
                continue;

            entity.SetGameSystem(this);
            entity.EnsureId();
            entity.SortSequence = _nextSortSequence++;
            _entities.Add(entity);
            UpdateTagIndexForEntity(entity, true);
            UpdateIdIndexForEntity(entity, true);
            UpdateSpatialGridForEntity(entity, true);
        }
        _sortDirty = true;
    }

    /// <summary>Collects an entity and all of its descendants (depth-first) into a new list.</summary>
    private static List<Entity> CollectSubtree(Entity root)
    {
        var result = new List<Entity>();
        void Walk(Entity e)
        {
            result.Add(e);
            foreach (var child in e.Children)
                Walk(child);
        }
        Walk(root);
        return result;
    }

    /// <summary>
    /// Removes all entities from the system.
    /// </summary>
    public void ClearEntities()
    {
        Console.WriteLine($"[EntitySystem] ClearEntities: destroying {_entities.Count} entities...");
        for (int i = _entities.Count - 1; i >= 0; i--)
        {
            var entity = _entities[i];
            Console.WriteLine($"[EntitySystem]   Destroying [{i}]: {entity.GetType().Name} (Id={entity.Id})");
            try
            {
                entity.OnDestroy();
                Console.WriteLine($"[EntitySystem]   OnDestroy completed for {entity.GetType().Name}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EntitySystem]   ERROR in OnDestroy for {entity.GetType().Name} (Id={entity.Id}): {ex.GetType().Name}: {ex.Message}");
                Console.WriteLine($"[EntitySystem]   Stack: {ex.StackTrace?.Split('\n').Take(5).Aggregate((a, b) => a + "\n" + b)}");
                throw;
            }
            _entities.RemoveAt(i);
        }
        // Clear all indexes so saved IDs can be reused on load
        _idIndex.Clear();
        _tagIndex.Clear();
        Console.WriteLine("[EntitySystem] ClearEntities: done (indexes cleared)");
    }

    /// <summary>
    /// Registers a prefab from an XML asset. Re-registering the same name replaces the
    /// previous definition and logs a warning — registration is idempotent by design.
    /// </summary>
    /// <param name="name">The unique name to assign to this prefab.</param>
    /// <param name="assetName">The name of the XML asset containing the <c>&lt;Prefab&gt;</c> definition.</param>
    public void RegisterPrefab(string name, string assetName)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Prefab name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(assetName)) throw new ArgumentException("Asset name cannot be empty.", nameof(assetName));

        var prefab = Serialization.EntityPrefabLoader.LoadFromAsset(assetName);
        RegisterPrefab(name, prefab);
    }

    /// <summary>
    /// Registers an already-constructed prefab under the given name (e.g. one parsed with
    /// <see cref="Serialization.EntityPrefabLoader.LoadFromXml"/>).
    /// Re-registering the same name replaces the previous definition and logs a warning.
    /// </summary>
    /// <param name="name">The name to instantiate the prefab by.</param>
    /// <param name="prefab">The prefab to register.</param>
    public void RegisterPrefab(string name, Prefab prefab)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Prefab name cannot be empty.", nameof(name));

        bool replaced = _prefabs.ContainsKey(name);
        _prefabs[name] = prefab ?? throw new ArgumentNullException(nameof(prefab));
        if (replaced)
            Console.WriteLine($"[EntitySystem] RegisterPrefab: '{name}' was already registered — replacing with the new definition.");
    }

    /// <summary>
    /// Returns true if a prefab with the given name is registered.
    /// </summary>
    /// <param name="name">The prefab name to look up (case-insensitive).</param>
    public bool HasPrefab(string name)
        => !string.IsNullOrWhiteSpace(name) && _prefabs.ContainsKey(name);

    /// <summary>
    /// Tries to retrieve the registered prefab under the given name without instantiating it.
    /// Read-only: callers receive the live instance, so treat it as immutable (clone before mutating).
    /// </summary>
    /// <param name="name">The registered prefab name.</param>
    /// <param name="prefab">When true, the registered prefab; otherwise null.</param>
    /// <returns>True when a prefab is registered under the given name.</returns>
    public bool TryGetPrefab(string name, out Prefab? prefab)
    {
        if (!string.IsNullOrWhiteSpace(name) && _prefabs.TryGetValue(name, out var found))
        {
            prefab = found;
            return true;
        }

        prefab = null;
        return false;
    }

    /// <summary>
    /// Instantiates a prefab straight from a Content XML asset with zero registration calls.
    /// On first use the asset is loaded and cached under its base name (the file name without
    /// extension), so subsequent instantiations reuse the parsed prefab. An explicit
    /// <see cref="RegisterPrefab(string, CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Serialization.Prefab)"/> call for the same name always wins over the lazy cache.
    /// </summary>
    /// <param name="assetName">The name of the XML asset containing the prefab definition.</param>
    /// <param name="position">The world position to place the instantiated entity.</param>
    /// <returns>The newly created entity.</returns>
    public Entity InstantiateFromAsset(string assetName, Vector2 position)
        => InstantiateFromAsset(assetName, position, null, null);

    /// <summary>
    /// Instantiates a prefab straight from a Content XML asset with zero registration calls,
    /// applying per-instantiation component property overrides. See <see cref="InstantiateFromAsset(string, Vector2)"/>
    /// for the lazy-registration semantics.
    /// </summary>
    /// <param name="assetName">The name of the XML asset containing the prefab definition.</param>
    /// <param name="position">The world position to place the instantiated entity.</param>
    /// <param name="overrides">Optional map of component type name → property name → value string.</param>
    /// <returns>The newly created entity.</returns>
    public Entity InstantiateFromAsset(string assetName, Vector2 position,
        IReadOnlyDictionary<string, Dictionary<string, string>>? overrides)
        => InstantiateFromAsset(assetName, position, overrides, null);

    /// <summary>
    /// Instantiates a prefab straight from a Content XML asset with zero registration calls,
    /// applying per-instantiation component and entity-level property overrides. See
    /// <see cref="InstantiateFromAsset(string, Vector2)"/> for the lazy-registration semantics.
    /// </summary>
    /// <param name="assetName">The name of the XML asset containing the prefab definition.</param>
    /// <param name="position">The world position to place the instantiated entity.</param>
    /// <param name="overrides">Optional map of component type name → property name → value string.</param>
    /// <param name="entityOverrides">
    /// Optional map of entity property name → value string, applied to the created entity itself
    /// (not a component) before <c>OnStart</c>/<c>OnAttach</c>.
    /// </param>
    /// <returns>The newly created entity.</returns>
    public Entity InstantiateFromAsset(string assetName, Vector2 position,
        IReadOnlyDictionary<string, Dictionary<string, string>>? overrides,
        IReadOnlyDictionary<string, string>? entityOverrides)
    {
        if (string.IsNullOrWhiteSpace(assetName)) throw new ArgumentException("Asset name cannot be empty.", nameof(assetName));

        var prefabName = Path.GetFileNameWithoutExtension(assetName);
        if (!HasPrefab(prefabName))
            RegisterPrefab(prefabName, assetName);

        return Instantiate(prefabName, position, overrides, entityOverrides);
    }

    /// <summary>
    /// Instantiates an entity from a registered prefab at the specified position.
    /// </summary>
    /// <param name="prefabName">The name of the registered prefab to use.</param>
    /// <param name="position">The world position to place the instantiated entity.</param>
    /// <returns>The newly created entity.</returns>
    public Entity Instantiate(string prefabName, Vector2 position)
        => Instantiate(prefabName, position, null, null);

    /// <summary>
    /// Instantiates an entity from a registered prefab at the specified position,
    /// applying per-instantiation component property overrides. Overrides are merged into a
    /// copy of the prefab before any component is attached, so components see the final values
    /// in <c>OnAttach</c>. The registered prefab itself is never mutated.
    /// </summary>
    /// <param name="prefabName">The name of the registered prefab to use.</param>
    /// <param name="position">The world position to place the instantiated entity.</param>
    /// <param name="overrides">
    /// Optional map of component type name → property name → value string.
    /// A component key matching an existing prefab component merges into it;
    /// a key matching no component adds a new component definition.
    /// </param>
    /// <returns>The newly created entity.</returns>
    public Entity Instantiate(string prefabName, Vector2 position,
        IReadOnlyDictionary<string, Dictionary<string, string>>? overrides)
        => Instantiate(prefabName, position, overrides, null);

    /// <summary>
    /// Instantiates an entity from a registered prefab at the specified position, applying
    /// per-instantiation component and entity-level property overrides. Both are merged into a
    /// copy of the prefab before any component is attached or started, so components and the entity
    /// itself see the final values in <c>OnStart</c>/<c>OnAttach</c>. The registered prefab is never mutated.
    /// </summary>
    /// <param name="prefabName">The name of the registered prefab to use.</param>
    /// <param name="position">The world position to place the instantiated entity.</param>
    /// <param name="overrides">
    /// Optional map of component type name → property name → value string.
    /// A component key matching an existing prefab component merges into it;
    /// a key matching no component adds a new component definition.
    /// </param>
    /// <param name="entityOverrides">
    /// Optional map of entity property name → value string, applied to the created entity itself
    /// (not a component) before <c>OnStart</c>/<c>OnAttach</c>.
    /// </param>
    /// <returns>The newly created entity.</returns>
    public Entity Instantiate(string prefabName, Vector2 position,
        IReadOnlyDictionary<string, Dictionary<string, string>>? overrides,
        IReadOnlyDictionary<string, string>? entityOverrides)
    {
        if (!_prefabs.TryGetValue(prefabName, out var prefab))
            throw new KeyNotFoundException($"Prefab '{prefabName}' is not registered.");

        var effective = Serialization.PrefabOverrides.Apply(prefab, overrides, entityOverrides);
        var entity = Serialization.EntityPrefabLoader.Instantiate(effective, this, position);

        // Record the registered prefab name so saving (which requires a known prefab) can recreate it.
        // Only the root is stamped: child entities are recreated as part of the root's subtree.
        entity.SetPrefabName(prefabName);

        return entity;
    }

    /// <summary>
    /// Saves the state of all entities carrying an <see cref="Serialization.ISaveableComponent"/> to an XML file.
    /// </summary>
    /// <param name="filePath">The path to save the game state file.</param>
    public void SaveState(string filePath)
    {
        Serialization.GameStateSerializer.SaveState(this, filePath);
    }

    /// <summary>
    /// Loads a game state from an XML file and applies it to the entity system.
    /// Entities with matching IDs are updated in place; entities without a match are created.
    /// </summary>
    /// <param name="filePath">The path to the game state file.</param>
    public void LoadState(string filePath)
    {
        Serialization.GameStateSerializer.LoadState(this, filePath);
    }

    /// <summary>
    /// Releases all resources used by the <see cref="EntitySystem"/>.
    /// Implements <see cref="IDisposable.Dispose"/>.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases unmanaged and optionally managed resources.
    /// </summary>
    /// <param name="disposing">True to release both managed and unmanaged resources; false to release only unmanaged.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
            return;

        ClearEntities();
        _entities.Clear();
        _tagIndex.Clear();
        _idIndex.Clear();
        _pools.Clear();
        _prefabs.Clear();
        _pendingSpawns.Clear();
        _spatialGrid?.Clear();
    }

    /// <summary>
    /// Ensures the spatial grid is initialized.
    /// </summary>
    private void EnsureSpatialGrid()
    {
        if (_spatialGrid == null)
            _spatialGrid = new SpatialGrid(SpatialCellSize);
    }

    /// <summary>
    /// Updates the spatial grid when an entity is added or removed.
    /// </summary>
    /// <param name="entity">The entity to update in the spatial grid.</param>
    /// <param name="adding">True to add the entity, false to remove it.</param>
    private void UpdateSpatialGridForEntity(Entity entity, bool adding)
    {
        if (!SpatialPartitioningEnabled)
            return;

        EnsureSpatialGrid();

        if (adding)
            _spatialGrid!.Insert(entity);
        else
            _spatialGrid!.Remove(entity);
    }

    /// <summary>
    /// Called by an entity when a tag is added.
    /// </summary>
    /// <param name="entity">The entity that added the tag.</param>
    /// <param name="tag">The tag that was added.</param>
    internal void OnEntityTagAdded(Entity entity, string tag)
    {
        if (!_tagIndex.TryGetValue(tag, out var list))
        {
            list = new List<Entity>();
            _tagIndex[tag] = list;
        }
        if (!list.Contains(entity))
            list.Add(entity);
    }

    /// <summary>
    /// Called by an entity when a tag is removed.
    /// </summary>
    /// <param name="entity">The entity that removed the tag.</param>
    /// <param name="tag">The tag that was removed.</param>
    internal void OnEntityTagRemoved(Entity entity, string tag)
    {
        if (_tagIndex.TryGetValue(tag, out var list))
        {
            list.Remove(entity);
            if (list.Count == 0)
                _tagIndex.Remove(tag);
        }
    }

    /// <summary>
    /// Called by an entity when its ID changes.
    /// </summary>
    /// <param name="entity">The entity whose ID changed.</param>
    /// <param name="newId">The new ID.</param>
    internal void OnEntityIdChanged(Entity entity, string newId)
    {
        // Remove old ID from index if it existed
        var oldId = entity.Id;
        if (!string.IsNullOrEmpty(oldId) && oldId != newId)
            _idIndex.Remove(oldId);

        // Check for duplicate
        if (_idIndex.ContainsKey(newId))
            throw new InvalidOperationException($"Duplicate entity ID '{newId}'. Each entity must have a unique identifier.");

        // Add new ID to index
        _idIndex[newId] = entity;
    }

    /// <summary>
    /// Updates the tag index when an entity's tags change or when an entity is created/destroyed.
    /// </summary>
    /// <param name="entity">The entity whose tags have changed.</param>
    /// <param name="adding">True to add the entity to the index, false to remove it.</param>
    private void UpdateTagIndexForEntity(Entity entity, bool adding)
    {
        if (adding)
            AddEntityTagsToIndex(entity);
        else
            RemoveEntityTagsFromIndex(entity);
    }

    /// <summary>
    /// Adds all tags of an entity to the tag index.
    /// </summary>
    private void AddEntityTagsToIndex(Entity entity)
    {
        foreach (var tag in entity.Tags.ToList())
        {
            if (!_tagIndex.TryGetValue(tag, out var list))
            {
                list = new List<Entity>();
                _tagIndex[tag] = list;
            }
            if (!list.Contains(entity))
                list.Add(entity);
        }
    }

    /// <summary>
    /// Removes all tags of an entity from the tag index.
    /// </summary>
    private void RemoveEntityTagsFromIndex(Entity entity)
    {
        foreach (var tag in entity.Tags.ToList())
        {
            if (!_tagIndex.TryGetValue(tag, out var list))
                continue;

            list.Remove(entity);
            if (list.Count == 0)
                _tagIndex.Remove(tag);
        }
    }

    /// <summary>
    /// Updates the ID index when an entity is created or destroyed.
    /// </summary>
    /// <param name="entity">The entity whose ID should be indexed.</param>
    /// <param name="adding">True to add the entity to the index, false to remove it.</param>
    private void UpdateIdIndexForEntity(Entity entity, bool adding)
    {
        var id = entity.Id;
        if (string.IsNullOrEmpty(id))
            return;

        if (adding)
        {
            // Only add if not already in index (SetId may have already registered it)
            if (!_idIndex.ContainsKey(id))
                _idIndex[id] = entity;
        }
        else
        {
            _idIndex.Remove(id);
        }
    }

    /// <summary>
    /// Schedules creation of a new entity after a specified delay at a given position.
    /// Uses the coroutine system for timing. The delayed spawn can be cancelled before it expires.
    /// </summary>
    /// <typeparam name="T">The type of entity to create.</typeparam>
    /// <param name="position">The position to spawn the entity at.</param>
    /// <param name="delay">The time to wait before spawning the entity.</param>
    /// <param name="args">Constructor arguments for the entity.</param>
    /// <returns>A unique spawn ID that can be used to cancel the pending spawn.</returns>
    public Guid SpawnAfter<T>(Vector2 position, TimeSpan delay, params object[] args) where T : Entity
    {
        if (delay.TotalMilliseconds < 0)
            throw new ArgumentOutOfRangeException(nameof(delay), "Delay cannot be negative.");

        var spawnId = Guid.NewGuid();
        _pendingSpawns[spawnId] = () =>
        {
            var entity = CreateEntity<T>(args);
            ((Entity)entity).Position = position;
        };

        CoroutineManager.StartCoroutine(SpawnAfterRoutine(spawnId, delay));
        return spawnId;
    }

    /// <summary>
    /// Cancels a pending delayed spawn by its spawn ID.
    /// </summary>
    /// <param name="spawnId">The unique spawn ID returned from <see cref="SpawnAfter{T}"/>.</param>
    /// <returns>True if the pending spawn was cancelled; otherwise, false.</returns>
    public bool CancelSpawnAfter(Guid spawnId)
    {
        if (_pendingSpawns.Remove(spawnId))
            return true;
        return false;
    }

    /// <summary>
    /// Coroutine that waits for the specified delay and then spawns an entity.
    /// </summary>
    private IEnumerator SpawnAfterRoutine(Guid spawnId, TimeSpan delay)
    {
        yield return new WaitForSeconds((float)delay.TotalSeconds);
        if (_pendingSpawns.TryGetValue(spawnId, out var createAction))
        {
            createAction();
            _pendingSpawns.Remove(spawnId);
        }
    }

    /// <summary>
    /// Coroutine that waits for the specified delay and then respawns an entity at a given position.
    /// </summary>
    private IEnumerator RespawnRoutine(Type entityType, Vector2 position, TimeSpan delay)
    {
        yield return new WaitForSeconds((float)delay.TotalSeconds);
        // Resolve a constructor accepting no required arguments, filling optional params with their defaults.
        object? instance = CreateInstanceWithOptionalParams(entityType, Array.Empty<object>());
        if (instance == null)
            yield break;

        Entity entity = (Entity)instance;

        entity.Position = position;
        RegisterEntity(entity);
        entity.OnStart();
    }
}

/// <summary>
/// The subset of the SpriteBatch draw surface <see cref="EntitySystem"/>'s render pipeline needs to emit its
/// batches: open/close a batch with an optional per-run effect and view matrix, keep a shader's projection
/// in sync, and draw one entity. Production forwards each call to a real SpriteBatch via
/// <see cref="SpriteBatchDrawTarget"/>; tests supply a recording fake so the grouping / effect-partition /
/// Begin-End logic can be asserted without a graphics device (same seam pattern as <c>IEntityDebugTarget</c>).
/// The fixed render states (deferred sort, alpha blend, point clamp, no cull) are an implementation detail of
/// the adapter and intentionally not part of this contract.
/// </summary>
internal interface IEntityDrawTarget
{
    /// <summary>Opens a batch bound to <paramref name="effect"/> (null = the SpriteBatch default) under the given view matrix.</summary>
    void Begin(Effect? effect, Matrix? viewMatrix);

    /// <summary>Closes the most recently opened batch.</summary>
    void End();

    /// <summary>Keeps <paramref name="effect"/>'s Projection uniform in sync with the current projection; a no-op when it exposes none.</summary>
    void SyncProjection(Effect? effect);

    /// <summary>Draws a single entity into the currently open batch.</summary>
    void DrawEntity(Entity entity);
}

/// <summary>Production <see cref="IEntityDrawTarget"/>: forwards each call to a real MonoGame <see cref="SpriteBatch"/>.</summary>
internal sealed class SpriteBatchDrawTarget : IEntityDrawTarget
{
    private readonly SpriteBatch _spriteBatch;

    public SpriteBatchDrawTarget(SpriteBatch spriteBatch) => _spriteBatch = spriteBatch;

    public void Begin(Effect? effect, Matrix? viewMatrix)
        => _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
            SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone,
            effect, viewMatrix);

    public void End() => _spriteBatch.End();

    public void SyncProjection(Effect? effect)
    {
        if (effect != null)
            CoreEssentials.Rendering.RenderPipeline.SyncEffectProjection(effect, _spriteBatch.GraphicsDevice);
    }

    public void DrawEntity(Entity entity) => entity.Render(_spriteBatch);
}
