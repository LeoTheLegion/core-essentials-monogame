using CoreEssentials.Assets;
using CoreEssentials.Coroutines;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Serialization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace CoreEssentials.Scenes;
/// <summary>
/// The SceneManager is responsible for managing the current scene and transitioning between scenes.
/// </summary>
public class SceneManager
{
    /// <summary>
    /// Reference to the MainGame instance that this SceneManager is associated with.
    /// </summary>
    readonly MainGame? _game;
    /// <summary>
    /// The current active scene.
    /// </summary>
    Scene? _currentScene;

    /// <summary>
    /// Persistent entities carried across a transition: detached from the scene being left and re-adopted
    /// into the scene being loaded, so they survive <c>LoadScene</c>. Empty outside of a transition.
    /// </summary>
    private readonly List<Entity> _carriedEntities = new();
    /// <summary>
    /// The next scene to be loaded.
    /// </summary>
    Scene? _nextScene;
    /// <summary>
    /// The loading screen scene used during transitions.
    /// </summary>
    Scene? _loadingScene;
    /// <summary>
    /// CoroutineOwner for managing scene transition coroutines.
    /// </summary>
    private readonly CoroutineOwner _coroutineOwner;
    /// <summary>
    /// Tracks the current transition coroutine ID.
    /// </summary>
    private Guid _transitionCoroutineId;
    /// <summary>
    /// Flag indicating whether a transition is in progress.
    /// </summary>
    private bool _isTransitioning;

    /// <summary>
    /// When true, the next transition loads the manifest's startup scene (the first &lt;GameScenes&gt; entry)
    /// instead of a pre-named scene. The name is resolved inside the transition coroutine, once the manifest
    /// has been read (it may have been registered by asset name and only just parsed). Set by
    /// <see cref="LoadStartupScene"/>.
    /// </summary>
    private bool _pendingStartup;

    /// <summary>
    /// The scene manifest that names the scenes this game may load by name, or null when none is set.
    /// When provided synchronously via <see cref="SetManifest"/>, it is validated immediately.
    /// </summary>
    private SceneManifest? _manifest;

    /// <summary>
    /// The scene manifest XML asset to resolve lazily (after the AssetManager is initialized) when the
    /// manifest was registered by asset name via <see cref="SetManifestAsset"/>. Null when a parsed
    /// manifest was supplied directly or no manifest is set.
    /// </summary>
    private string? _manifestAssetName;

    /// <summary>
    /// The pending navigation-completion event, if any (set by <see cref="NextScene"/>/<see cref="PreviousScene"/>,
    /// fired once the transition they started has swapped in the new scene).
    /// </summary>
    private Action<string>? _pendingNavigationEvent;

    /// <summary>
    /// The scene manifest this manager enforces, or null when none has been provided. Name-based loads
    /// (<see cref="LoadScene(string)"/> / <see cref="SetLoadingScene(string)"/>) require a manifest.
    /// </summary>
    public SceneManifest? Manifest => _manifest;

    /// <summary>
    /// Fired when navigation forward via <see cref="NextScene"/> has completed and the next scene is current,
    /// passing the new scene's asset name (or type name for unnamed scenes).
    /// </summary>
    public event Action<string>? SceneAdvanced;

    /// <summary>
    /// Fired when navigation back via <see cref="PreviousScene"/> has completed and the previous scene is current,
    /// passing the new scene's asset name (or type name for unnamed scenes).
    /// </summary>
    public event Action<string>? SceneRetreated;

    /// <summary>
    /// Gets the scene XML asset name this manifest was registered from, or null.
    /// </summary>
    public string? ManifestAssetName => _manifestAssetName;

    /// <summary>
    /// Gets the MainGame instance associated with this SceneManager.
    /// </summary>
    /// <returns>The MainGame instance.</returns>
    public MainGame? Game => _game;

    /// <summary>
    /// Gets the current active scene.
    /// </summary>
    /// <returns>The current scene.</returns>
    public Scene? CurrentScene => _currentScene;

    /// <summary>
    /// Gets the scene that is currently being transitioned to, or null when no transition is in progress.
    /// (Renamed from NextScene so that name could be taken by the <see cref="NextScene()"/> navigation method.)
    /// </summary>
    /// <returns>The pending scene.</returns>
    public Scene? PendingScene => _nextScene;

    /// <summary>
    /// Gets the loading screen scene used during transitions, or null when none is set.
    /// The loading screen stays loaded after a transition so it can be reused for the next one.
    /// </summary>
    public Scene? LoadingScene => _loadingScene;
    
    /// <summary>
    /// Gets whether a scene transition is in progress.
    /// </summary>
    /// <returns>True if a scene is currently loading; otherwise, false.</returns>
    public bool IsTransitioning => _isTransitioning;
    
    /// <summary>
    /// Gets the loading progress of the transition to the next scene (0.0 to 1.0).
    /// While the next scene is still loading this mirrors its loading progress; once it has
    /// finished loading but not yet been switched in, the load work is complete, so this
    /// reports 1.0 for the final frame before the swap. Returns 0 when no transition is
    /// happening (no next scene).
    /// </summary>
    public float TransitionProgress
    {
        get
        {
            if (_nextScene == null)
                return 0f;
            return _nextScene.IsLoading ? _nextScene.LoadingProgress : 1f;
        }
    }
    
    /// <summary>
    /// Initializes a new instance of the SceneManager class with the specified MainGame instance.
    /// </summary>
    /// <param name="game">The MainGame instance to associate with this SceneManager.</param>
    public SceneManager(MainGame game) : this()
    {
        _game = game;
    }

    /// <summary>
    /// Initializes a new instance of the SceneManager class.
    /// </summary>
    public SceneManager()
    {
        _currentScene = null;
        _nextScene = null;
        _loadingScene = null;
        _isTransitioning = false;
        _coroutineOwner = new CoroutineOwner();
    }

    /// <summary>
    /// Sets the scene to be used as a loading screen during transitions. This is the object-based escape
    /// hatch: it sets a concrete loading scene directly and is not subject to manifest enforcement (it has
    /// no asset name to check). Prefer the manifest's <c>&lt;LoadingScenes&gt;</c> for data-driven games.
    /// </summary>
    /// <param name="loadingScene">The loading screen scene.</param>
    public void SetLoadingScene(Scene loadingScene)
    {
        _loadingScene = loadingScene;
        _loadingScene.SetSceneManager(this);
    }

    /// <summary>
    /// Sets a data-driven loading screen from a scene XML asset (see <see cref="SceneParser"/>). Requires a
    /// scene manifest to be configured (<see cref="SetManifest"/> or <see cref="SetManifestAsset"/>); the
    /// screen name must be registered in the manifest's <c>&lt;LoadingScenes&gt;</c>. The file is parsed when
    /// the scene loads, so this can be called before the <see cref="CoreEssentials.Assets.AssetManager"/> is
    /// initialized.
    /// </summary>
    /// <param name="sceneAssetName">The name/key of the loading-screen XML asset (e.g., "loading.xml").</param>
    public void SetLoadingScene(string sceneAssetName)
    {
        EnsureManifestConfigured();
        SetLoadingScene(new DataDrivenScene(sceneAssetName));
    }

    /// <summary>
    /// Loads a data-driven scene from a scene XML asset (see <see cref="SceneParser"/>), wrapping it in a
    /// <see cref="DataDrivenScene"/> and transitioning to it. Requires a scene manifest to be configured
    /// (<see cref="SetManifest"/> or <see cref="SetManifestAsset"/>) and the scene name must be registered in
    /// the manifest's <c>&lt;GameScenes&gt;</c>. The file is parsed when the scene loads, so this can be called
    /// before the <see cref="CoreEssentials.Assets.AssetManager"/> is initialized (e.g. right after game
    /// construction, ahead of <c>Run()</c>).
    /// </summary>
    /// <param name="sceneAssetName">The name/key of the scene XML asset in the AssetManager (e.g., "HomeScene.xml").
    /// When null or empty, the manifest's startup scene — the first &lt;GameScenes&gt; entry — is loaded instead. This is the
    /// library-owned default: callers pass the requested scene (or nothing) and the core decides what launches.</param>
    public void LoadScene(string? sceneAssetName)
    {
        EnsureManifestConfigured();

        // The "no scene supplied" case boots the manifest's first entry — a core rule, not a caller concern.
        if (string.IsNullOrWhiteSpace(sceneAssetName))
        {
            LoadStartupScene();
            return;
        }

        LoadScene(new DataDrivenScene(sceneAssetName));
    }

    /// <summary>
    /// Loads the specified scene with a transition.
    /// The transition process is fully handled by coroutines, not in the Update method.
    /// </summary>
    /// <param name="scene">The scene to be loaded.</param>
    public void LoadScene(Scene scene)
    {
        if (BeginTransition(scene))
            Console.WriteLine($"Started loading scene: {scene.GetType().Name}");
    }

    /// <summary>
    /// Loads the manifest's startup scene — the first entry in the manifest's ordered &lt;GameScenes&gt; list.
    /// The scene name is resolved inside the transition coroutine, once the manifest has been read (it may
    /// have been registered by asset name via <see cref="SetManifestAsset"/> and only just parsed). Requires a
    /// manifest to be configured; throws when none is set or it declares no game scenes. This is the data-driven
    /// boot path: call this (rather than naming a scene) so the first &lt;GameScenes&gt; entry alone decides what
    /// launches.
    /// </summary>
    public void LoadStartupScene()
    {
        EnsureManifestConfigured();

        if (!BeginTransition(null, startup: true))
            return;

        Console.WriteLine("Started loading the manifest's startup scene (first <GameScenes> entry)");
    }

    /// <summary>
    /// Begins a transition to <paramref name="scene"/> (or, when <paramref name="startup"/>, to the manifest's
    /// first game scene resolved during the transition). Returns false — without starting anything — when a
    /// transition is already in progress. Shared by the public load entry points so they all cancel any prior
    /// transition coroutine and run the same unfailable transition.
    /// </summary>
    private bool BeginTransition(Scene? scene, bool startup = false)
    {
        // If a transition is already in progress, don't start another one
        if (_isTransitioning)
        {
            Console.WriteLine(scene != null
                ? $"Cannot load scene {scene.GetType().Name} - another scene is already loading"
                : "Cannot load startup scene - another scene is already loading");
            return false;
        }

        _nextScene = scene;
        if (_nextScene != null)
            _nextScene.SetSceneManager(this);
        _pendingStartup = startup;

        // Cancel any existing transition coroutine
        if (_transitionCoroutineId != Guid.Empty)
        {
            _coroutineOwner.StopCoroutine(_transitionCoroutineId);
        }

        // A single unified transition coroutine resolves the manifest, enforces membership, and picks the
        // per-scene loading screen. It is UNFAILABLE: a missing/unparseable manifest or an unregistered
        // scene must error out (propagate) rather than be silently logged and swallowed.
        _transitionCoroutineId = _coroutineOwner.StartCoroutine(RunTransition(), "SceneTransition", allowFailure: false);

        _isTransitioning = true;
        return true;
    }

    /// <summary>
    /// Configures the scene manifest that gates all name-based loads. When supplied parsed, it is used
    /// immediately; a later <see cref="SetManifestAsset"/> call supersedes it.
    /// </summary>
    /// <param name="manifest">The parsed manifest (see <see cref="SceneManifest.Parse"/>).</param>
    public void SetManifest(SceneManifest manifest)
    {
        _manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
        _manifestAssetName = null;
    }

    /// <summary>
    /// Registers the scene manifest by its XML asset name (e.g. "scenes.xml"). The file is read and parsed
    /// lazily — on the first transition, once the <see cref="CoreEssentials.Assets.AssetManager"/> has been
    /// initialized — so this can be called right after game construction, ahead of <c>Run()</c>. This is the
    /// code-as-data entry point: without a manifest (or an unresolvable one), name-based loads error out.
    /// </summary>
    /// <param name="assetName">The name/key of the scene-manifest XML asset in the AssetManager.</param>
    public void SetManifestAsset(string assetName)
    {
        if (string.IsNullOrWhiteSpace(assetName))
            throw new ArgumentNullException(nameof(assetName));
        _manifestAssetName = assetName;
        _manifest = null;
    }

    /// <summary>
    /// Advances to the next scene in the manifest's ordered <c>&lt;GameScenes&gt;</c> list (±1 from the current
    /// scene, clamped) and transitions to it via the normal path — so per-scene loading screens apply. Clamping:
    /// calling this on the last scene is a no-op with a console note. It is also a no-op when there is no
    /// manifest, when the current scene is not tracked in the manifest (e.g. loaded object-based), or when a
    /// transition is already in progress. When the navigation succeeds, <see cref="SceneAdvanced"/> fires once
    /// the new scene has been swapped in.
    /// </summary>
    public void NextScene()
    {
        var target = ResolveNavigationTarget(+1);
        if (target == null) return;

        _pendingNavigationEvent = SceneAdvanced;
        LoadScene(target);
    }

    /// <summary>
    /// Retreats to the previous scene in the manifest's ordered <c>&lt;GameScenes&gt;</c> list (±1 from the
    /// current scene, clamped) and transitions to it via the normal path — so per-scene loading screens apply.
    /// Clamping: calling this on the first scene is a no-op with a console note. It is also a no-op when there
    /// is no manifest, when the current scene is not tracked in the manifest (e.g. loaded object-based), or
    /// when a transition is already in progress. When the navigation succeeds, <see cref="SceneRetreated"/>
    /// fires once the new scene has been swapped in.
    /// </summary>
    public void PreviousScene()
    {
        var target = ResolveNavigationTarget(-1);
        if (target == null) return;

        _pendingNavigationEvent = SceneRetreated;
        LoadScene(target);
    }

    /// <summary>
    /// Resolves the manifest-tracked scene name to navigate to, or null (with a console note) when navigation
    /// is not possible: no manifest, a transition already in progress, or a current scene that is not a
    /// registered entry. The result is clamped to the ends of the list.
    /// </summary>
    private string? ResolveNavigationTarget(int direction)
    {
        // Navigation is a runtime call, so it must not force the deferred asset parse (that happens on the
        // first transition). If the manifest has not been resolved yet, there is nothing to navigate over.
        if (_manifest == null)
        {
            Console.WriteLine("Navigation ignored: no scene manifest is configured (or it has not been resolved yet).");
            return null;
        }

        var manifest = _manifest;

        if (_isTransitioning)
        {
            Console.WriteLine("Navigation ignored: a scene transition is already in progress.");
            return null;
        }

        if (_currentScene is not DataDrivenScene { AssetName: { } name })
        {
            Console.WriteLine($"Navigation ignored: the current scene ({_currentScene?.GetType().Name ?? "none"}) is not tracked in the scene manifest.");
            return null;
        }

        var index = manifest.IndexOf(name);
        if (index < 0)
        {
            Console.WriteLine($"Navigation ignored: the current scene '{name}' is not registered in the scene manifest.");
            return null;
        }

        var targetIndex = index + direction;
        if (targetIndex < 0 || targetIndex >= manifest.GameScenes.Count)
        {
            Console.WriteLine(direction > 0
                ? $"Already at the last scene ('{name}'); NextScene() is a no-op."
                : $"Already at the first scene ('{name}'); PreviousScene() is a no-op.");
            return null;
        }

        return manifest.GameScenes[targetIndex].Name;
    }

    /// <summary>
    /// Fires the pending navigation-completion event (if any) with the new current scene's display name, and
    /// clears it. Called at both completion points of the transition coroutine.
    /// </summary>
    private void CompleteNavigation()
    {
        var completed = _pendingNavigationEvent;
        _pendingNavigationEvent = null;
        if (completed != null && _currentScene != null)
            completed(DescribeScene(_currentScene));
    }

    /// <summary>
    /// A scene's display name for events: its asset name when it is a named data-driven scene, otherwise its
    /// type name.
    /// </summary>
    private static string DescribeScene(Scene scene)
        => scene is DataDrivenScene { AssetName: { } name } ? name : scene.GetType().Name;

    /// <summary>
    /// Throws when no manifest has been configured at all — i.e. neither a parsed manifest nor a deferred
    /// asset name. Called synchronously by the name-based load overloads so "no manifest provided" fails fast
    /// at the call site rather than deep in the transition coroutine.
    /// </summary>
    private void EnsureManifestConfigured()
    {
        if (_manifest == null && _manifestAssetName == null)
            throw new InvalidOperationException(
                "No scene manifest is configured. Call SetManifest(...) or SetManifestAsset(...) before loading a scene by name.");
    }

    /// <summary>
    /// Resolves the effective manifest, parsing it from its registered asset on first use (deferred until the
    /// <see cref="CoreEssentials.Assets.AssetManager"/> is initialized). Returns null when no manifest is
    /// configured at all. Throws when a deferred asset cannot be read or parsed — this runs inside an
    /// unfailable transition coroutine, so the failure propagates and the game errors out.
    /// </summary>
    private SceneManifest? ResolveManifest()
    {
        if (_manifest != null) return _manifest;
        if (_manifestAssetName == null) return null;

        var xml = AssetManager.LoadAsset<XMLAsset>(_manifestAssetName);
        if (xml.XMLContent == null)
            throw new InvalidOperationException($"Scene manifest asset '{_manifestAssetName}' has no content loaded.");

        _manifest = SceneManifest.Parse(xml.XMLContent);
        Console.WriteLine($"Scene manifest resolved from '{_manifestAssetName}': {string.Join(", ", _manifest.GameScenes.Select(e => e.Name))}");
        return _manifest;
    }

    /// <summary>
    /// The unified scene-transition coroutine. It (1) resolves the manifest — deferred until the AssetManager
    /// is available when registered by asset name — and enforces that a named scene is registered, then
    /// (2) runs either a direct transition or one routed through the resolved per-scene loading screen.
    /// </summary>
    private IEnumerator RunTransition()
    {
        // Step 0a — when booting the startup scene, resolve its name from the manifest now that it is read.
        if (_pendingStartup)
        {
            _pendingStartup = false;

            var startupManifest = ResolveManifest();
            if (startupManifest == null || startupManifest.GameScenes.Count == 0)
                throw new InvalidOperationException(
                    "Cannot load the startup scene: no game scenes are registered in the scene manifest.");

            var startupName = startupManifest.StartupScene;
            Console.WriteLine($"Resolving startup scene from manifest: '{startupName}'");
            _nextScene = new DataDrivenScene(startupName);
            _nextScene.SetSceneManager(this);
        }

        if (_nextScene == null)
            throw new InvalidOperationException("Next scene is null during transition");

        // Step 0b — resolve + enforce (deferred so a manifest registered by asset name can be read after init).
        var manifest = ResolveManifest();
        EnforceMembership(manifest);

        // Step 1 — pick this transition's loading screen (may be null for a direct transition).
        var loadingScreen = ResolveTransitionLoadingScreen(manifest);

        if (loadingScreen == null)
        {
            // Direct transition without a loading screen.
            Console.WriteLine("Starting direct scene transition");
            _nextScene.Load();
            while (_nextScene.IsLoading)
                yield return null;

            // Carry persistent entities out of the outgoing scene before it is torn down, then re-adopt
            // them into the freshly loaded incoming scene so they survive the transition.
            CarryPersistentEntities(_currentScene);

            if (_currentScene != null)
            {
                Console.WriteLine($"Unloading scene: {_currentScene.GetType().Name}");
                _currentScene.Unload();
            }

            AdoptCarriedEntities(_nextScene);

            _currentScene = _nextScene;
            _nextScene = null;
            _isTransitioning = false;
            Console.WriteLine("Direct scene transition complete");
            CompleteNavigation();
            yield break;
        }

        // Transition with a loading screen.
        Console.WriteLine("Starting scene transition with loading screen");

        // Step 2 — show the loading screen (unloading the current scene first).
        // Carry persistent entities out before the scene is torn down so they survive the transition.
        CarryPersistentEntities(_currentScene);

        if (_currentScene != null)
        {
            Console.WriteLine($"Unloading scene: {_currentScene.GetType().Name}");
            _currentScene.Unload();
        }

        Console.WriteLine("Loading transition screen");
        loadingScreen.Load();
        while (loadingScreen.IsLoading)
            yield return null;

        _currentScene = loadingScreen;
        Console.WriteLine("Transition screen ready");

        // Step 3 — load the target scene in the background.
        _nextScene.Load();
        while (_nextScene.IsLoading)
        {
            // This allows the loading screen to update and display progress.
            yield return null;
        }

        // Target scene is loaded, switch to it.
        Console.WriteLine($"Target scene loaded, switching from loading screen to: {_nextScene.GetType().Name}");

        // Unload the loading screen before swapping so its canvas detaches from the global GUI and stops
        // rendering on top of the new scene (a per-scene screen is re-resolved on the next transition).
        // Carry persistent entities out of the loading screen first — the loading screen is the
        // declaration site for the nav singleton, so it must survive into the target scene.
        CarryPersistentEntities(loadingScreen);
        Console.WriteLine("Unloading loading screen");
        loadingScreen.Unload();

        // Re-adopt the carried persistent entities into the freshly loaded target scene.
        AdoptCarriedEntities(_nextScene);

        _currentScene = _nextScene;
        _nextScene = null;
        _isTransitioning = false;
        Console.WriteLine("Scene transition complete");
        CompleteNavigation();
    }

    /// <summary>
    /// Enforces that a named (data-driven) scene is registered in the manifest. Object-based scenes with no
    /// asset name are an escape hatch and are not checked. Throws a descriptive error naming the offending
    /// scene and the registered list when it is not found. Runs inside an unfailable transition coroutine, so
    /// the failure propagates and the game errors out.
    /// </summary>
    private void EnforceMembership(SceneManifest? manifest)
    {
        if (manifest == null) return;
        if (_nextScene is not DataDrivenScene { AssetName: { } name }) return;

        if (manifest.IndexOf(name) < 0)
            throw new InvalidOperationException(
                $"Cannot load scene '{name}': it is not registered in the scene manifest. " +
                $"Registered scenes: {string.Join(", ", manifest.GameScenes.Select(e => e.Name))}.");
    }

    /// <summary>
    /// Resolves the loading screen for this transition. When a manifest governs a named scene, the per-scene
    /// resolution applies (the scene's own attribute, else the default, else none); an already-configured
    /// matching loading scene is reused, otherwise a fresh one is created and stored so <see cref="LoadingScene"/>
    /// reflects what is actually in use. Without a manifest (or for unnamed scenes), the explicitly-set
    /// <c>_loadingScene</c> is used as-is (the object-based path).
    /// </summary>
    private Scene? ResolveTransitionLoadingScreen(SceneManifest? manifest)
    {
        if (manifest != null && _nextScene is DataDrivenScene { AssetName: { } name })
        {
            var screenName = manifest.LoadingScreenFor(name);
            if (screenName == null) return null; // this scene opts out of a loading screen

            if (_loadingScene is DataDrivenScene { AssetName: { } current } && current == screenName)
                return _loadingScene; // reuse the already-configured instance

            var fresh = new DataDrivenScene(screenName);
            fresh.SetSceneManager(this);
            _loadingScene = fresh;
            return fresh;
        }

        return _loadingScene;
    }

    /// <summary>
    /// Updates the current scene.
    /// This method should be called in the game's update loop.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    public void Update(GameTime gameTime)
    {
        // Only update the current scene - scene transitions are handled by coroutines
        _currentScene?.Update(gameTime);
    }
    
    /// <summary>
    /// Performs a fixed update on the current scene.
    /// This method should be called in the game's fixed update loop.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    public void FixedUpdate(GameTime gameTime)
    {
        _currentScene?.FixedUpdate(gameTime);
    }

    /// <summary>
    /// Notifies the current scene that the application has been paused or resumed.
    /// The scene forwards the call to all registered <see cref="CoreEssentials.GameSystems.IPausableGameSystem"/> instances.
    /// </summary>
    /// <param name="paused">True when the application is being paused, false when resuming.</param>
    public void OnApplicationPause(bool paused)
    {
        _currentScene?.OnApplicationPause(paused);
    }

    /// <summary>
    /// Draws the current scene.
    /// This method should be called in the game's draw loop.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    /// <param name="spriteBatch">The SpriteBatch used for drawing.</param>
    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        _currentScene?.Draw(gameTime, spriteBatch);
    }

    /// <summary>
    /// Draws the current scene's screen-space GUI. Kept separate from <see cref="Draw"/> so the
    /// game loop can run it after the render pipeline's post passes — full-screen overlays dim
    /// the world but never the HUD. No-op when no scene is loaded.
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch used to draw the GUI.</param>
    /// <param name="transform">Optional transform mapping logical GUI coordinates to the backbuffer.</param>
    public void DrawScreenSpaceGui(SpriteBatch spriteBatch, Matrix? transform = null)
    {
        _currentScene?.DrawScreenSpaceGui(spriteBatch, transform);
    }

    /// <summary>
    /// Detaches every top-level entity tagged <c>persist</c> from the scene being left and stages it in
    /// <see cref="_carriedEntities"/> so it can be re-adopted into the incoming scene. The entities are not
    /// destroyed — their state (e.g. a looping audio instance, which lives in the global AudioManager) is
    /// preserved across the transition. A persistent root's whole subtree travels with it. No-op when there is
    /// no current scene or none of its entities carry the tag.
    /// </summary>
    private void CarryPersistentEntities(Scene? outgoingScene)
    {
        if (outgoingScene == null) return;

        var systems = outgoingScene.GetGameSystems<EntitySystem>();
        if (systems.Length == 0) return;

        // Snapshot the roots first: a persistent root's subtree is carried whole, so we detach only the
        // top-level entities that carry the tag and let their children travel with them.
        var roots = new List<Entity>();
        foreach (var system in systems)
            foreach (var entity in system.GetEntities())
                if (entity.HasTag("persist"))
                    roots.Add(entity);

        foreach (var root in roots)
        {
            root.GetEntitySystem()?.DetachEntity(root);

            // A fresh instance can supersede a previously staged one: every transition
            // reloads the loading screen, which re-creates the nav singleton under the
            // same Id. Without this dedup the staged list grows by one copy per
            // transition and every adopted copy fires its buttons. Drop (and destroy)
            // any staged root with the same Id so only the newest instance is adopted.
            if (!string.IsNullOrEmpty(root.Id))
            {
                for (int i = _carriedEntities.Count - 1; i >= 0; i--)
                {
                    if (_carriedEntities[i].Id == root.Id)
                    {
                        _carriedEntities[i].Destroy();
                        _carriedEntities.RemoveAt(i);
                    }
                }
            }

            if (!_carriedEntities.Contains(root))
                _carriedEntities.Add(root);
        }
    }

    /// <summary>
    /// Re-adopts the entities staged by <see cref="CarryPersistentEntities"/> into the incoming scene's first
    /// entity system, clearing the staging list. Runs after the incoming scene has loaded its own systems so
    /// the carried entities are driven from that point on. No-op when nothing is staged.
    /// </summary>
    private void AdoptCarriedEntities(Scene? incomingScene)
    {
        if (_carriedEntities.Count == 0 || incomingScene == null) return;

        var systems = incomingScene.GetGameSystems<EntitySystem>();
        if (systems.Length == 0)
        {
            // The incoming scene has no entity system to host the carried entities — release them.
            foreach (var root in _carriedEntities)
                root.Destroy();
            _carriedEntities.Clear();
            return;
        }

        foreach (var root in _carriedEntities)
            systems[0].AdoptEntity(root);
        _carriedEntities.Clear();
    }
}
