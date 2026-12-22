using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections;
using CoreEssentials.GameSystems;
using CoreEssentials.Coroutines;
using CoreEssentials.Assets;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Serialization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Scenes;

/// <summary>
/// Represents a self-contained game scene containing game systems, entities, and scene-specific logic.
/// </summary>
public abstract class Scene
{
    /// <summary>
    /// Reference to the SceneManager that manages this scene.
    /// </summary>
    private SceneManager? _sceneManager;

    /// <summary>
    /// Gets the <see cref="SceneManager"/> responsible for managing this scene.
    /// </summary>
    public SceneManager SceneManager => _sceneManager ?? throw new InvalidOperationException("SceneManager has not been assigned.");

    /// <summary>
    /// Gets the <see cref="SceneManager"/> responsible for managing this scene, or null when none
    /// has been assigned yet. Use from components that must tolerate running before assignment.
    /// </summary>
    public SceneManager? SceneManagerOrNull => _sceneManager;
    
    /// <summary>
    /// Collection of all registered game systems mapped by their type.
    /// </summary>
    private readonly Dictionary<Type, GameSystem> _gameSystems = new Dictionary<Type, GameSystem>();

    /// <summary>
    /// Array of game systems that implement the IUpdateGameSystem interface.
    /// </summary>
    private IUpdateGameSystem[] _updateSystems = Array.Empty<IUpdateGameSystem>();

    /// <summary>
    /// Array of game systems that implement the IDrawGameSystem interface.
    /// </summary>
    private IDrawGameSystem[] _drawSystems = Array.Empty<IDrawGameSystem>();

    /// <summary>
    /// Array of game systems that implement the IFixedUpdateGameSystem interface.
    /// </summary>
    private IFixedUpdateGameSystem[] _fixedUpdateSystems = Array.Empty<IFixedUpdateGameSystem>();

    /// <summary>
    /// Array of game systems that implement the IPausableGameSystem interface.
    /// </summary>
    private IPausableGameSystem[] _pausableSystems = Array.Empty<IPausableGameSystem>();

    /// <summary>
    /// Tracks the current loading progress of the scene, from 0.0 to 1.0
    /// </summary>
    protected float _loadingProgress = 0f;
    
    /// <summary>
    /// Current status/description of what the scene is loading
    /// </summary>
    private string _loadingStatus = "Initializing...";

    /// <summary>
    /// Abstract method that must be implemented by derived classes to load and return an array of game systems.
    /// </summary>
    /// <returns>An array of GameSystem objects to be registered with the game.</returns>
    protected abstract GameSystem[] LoadGameSystems();

    /// <summary>
    /// Indicates whether the scene has been loaded and initialized.
    /// </summary>
    public bool IsLoaded {get; private set; }
    
    /// <summary>
    /// Indicates whether the scene is currently in the process of loading.
    /// </summary>
    public bool IsLoading {get; private set; }

    /// <summary>
    /// Gets the current loading progress of the scene as a value between 0.0 and 1.0.
    /// </summary>
    public float LoadingProgress => _loadingProgress;
    
    /// <summary>
    /// Gets or sets the current status message during scene loading.
    /// </summary>
    public string LoadingStatus 
    { 
        get => _loadingStatus; 
        protected set 
        { 
            _loadingStatus = value;
        } 
    }

    /// <summary>
    /// Default constructor for the Scene class.
    /// Initializes the IsLoaded property to false.
    /// </summary>
    protected Scene()
    {
        IsLoaded = false;
        IsLoading = false;
        _loadingProgress = 0f;
        LoadingStatus = "Initializing...";
    }

    /// <summary>
    /// Sets the SceneManager for this scene.
    /// This method is called by the SceneManager when the scene is loaded.
    /// </summary>
    public void SetSceneManager(SceneManager sceneManager)
    {
        _sceneManager = sceneManager;
    }
    
    /// <summary>
    /// Gets the current loading progress as a percentage (0-100).
    /// </summary>
    /// <returns>The loading progress as a percentage.</returns>
    public int GetLoadingProgressPercentage()
    {
        return (int)(_loadingProgress * 100);
    }

    /// <summary>
    /// Updates the loading progress and status with a single call
    /// </summary>
    /// <param name="progress">New progress value (0.0 to 1.0)</param>
    /// <param name="status">New status message</param>
    protected void UpdateLoadingProgress(float progress, string status)
    {
        _loadingProgress = Math.Clamp(progress, 0f, 1f);
        LoadingStatus = status;
    }

    /// <summary>
    /// Loads the scene and initializes all game systems.
    /// This method should be called when the scene is loaded by the SceneManager.
    /// </summary>
    public void Load()
    {
        if (IsLoading || IsLoaded)
            return;
            
        IsLoading = true;
        _loadingProgress = 0f;
        
        // Start the loading coroutine and mark it as unfailable to ensure errors are thrown
        CoroutineManager.StartCoroutine(LoadCoroutine(), false);
    }
    
    /// <summary>
    /// Coroutine that handles the loading process of the scene.
    /// </summary>
    /// <returns>An IEnumerator used by the coroutine system.</returns>
    private IEnumerator LoadCoroutine()
    {
        Console.WriteLine($"Starting to load scene: {this.GetType().Name}");
        
        // Phase 1: Load game systems (25% of progress)
        UpdateLoadingProgress(0.05f, "Loading game systems...");
        yield return null;  // Allow a frame to process to update UI
        
        GameSystem[] systems = LoadGameSystems();
        UpdateLoadingProgress(0.25f, "Registering game systems...");
        yield return null;
        
        // Phase 2: Register game systems (50% of progress)
        int totalSystems = systems.Length;
        for (int i = 0; i < systems.Length; i++)
        {
            if (_gameSystems.ContainsKey(systems[i].GetType()))
                throw new InvalidOperationException("Game system already exists: " + systems[i].GetType().Name);

            _gameSystems.Add(systems[i].GetType(), systems[i]);
            systems[i].SetScene(this);
            
            // Update progress based on registered systems
            _loadingProgress = 0.25f + (0.25f * ((float)(i + 1) / totalSystems));
            
            // Every few systems, yield to keep the game responsive
            if (i % 3 == 0)
                yield return null;
        }

        // Initialize game system arrays
        _updateSystems = systems.OfType<IUpdateGameSystem>().ToArray();
        _drawSystems = systems.OfType<IDrawGameSystem>().ToArray();
        _fixedUpdateSystems = systems.OfType<IFixedUpdateGameSystem>().ToArray();
        _pausableSystems = systems.OfType<IPausableGameSystem>().ToArray();

        Console.WriteLine("Loaded Update Systems: " + _updateSystems.Length.ToString());
        Console.WriteLine("Loaded Fixed Update Systems: " + _fixedUpdateSystems.Length.ToString());
        Console.WriteLine("Loaded Draw Systems: " + _drawSystems.Length.ToString());
        
        UpdateLoadingProgress(0.5f, "Starting game systems...");
        yield return null;

        // Call OnStart for all game systems
        foreach (var system in _gameSystems.Values)
        {
            system.OnStart();
        }
        
        UpdateLoadingProgress(0.5f, "Initializing scene..."); // Or a new progress point e.g. 0.6f
        yield return null;
        
        // Phase 3: Call onStart for additional initialization (50-100% progress)
        // Derived classes can update _loadingProgress during onStartCoroutine
        yield return OnStartCoroutine();
        
        // Ensure we reach 100% at the end
        UpdateLoadingProgress(1.0f, "Loading complete");
        IsLoaded = true;
        IsLoading = false;
        
        Console.WriteLine($"Scene loaded: {this.GetType().Name}");
    }
    
    /// <summary>
    /// Called when the scene is loaded and all game systems are registered.
    /// This coroutine allows for asynchronous initialization of the scene.
    /// </summary>
    /// <returns>An IEnumerator used by the coroutine system.</returns>
    protected abstract IEnumerator OnStartCoroutine();

    /// <summary>
    /// Gets a game system by its type.
    /// </summary>
    /// <typeparam name="T">The type of game system to retrieve.</typeparam>
    /// <returns>The requested game system.</returns>
    /// <exception cref="Exception">Thrown when the requested game system is not found.</exception>
    public T GetGameSystem<T>() where T : GameSystem
    {
        if (_gameSystems.TryGetValue(typeof(T), out var system))
            return (T)system;
        throw new KeyNotFoundException("Game system not found: " + typeof(T).Name);
    }

    /// <summary>
    /// Gets all registered game systems of the given type, without throwing when none are present.
    /// </summary>
    /// <typeparam name="T">The base type to collect.</typeparam>
    /// <returns>An array (possibly empty) of the matching game systems.</returns>
    public T[] GetGameSystems<T>() where T : GameSystem
        => _gameSystems.Values.OfType<T>().ToArray();

    /// <summary>
    /// Updates all game systems that implement the IUpdateGameSystem interface.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    public void Update(GameTime gameTime)
    {
        // Don't update if scene isn't loaded yet
        if (!IsLoaded) 
            return;
            
        // Update all game systems that implement IUpdateGameSystem
        for (int i = 0; i < _updateSystems.Length; i++)
        {
            _updateSystems[i].Update(gameTime);
        }
    }

    /// <summary>
    /// Updates all game systems that implement the IFixedUpdateGameSystem interface.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    /// <remarks>This method is called at a fixed interval, typically for physics updates.</remarks>
    public void FixedUpdate(GameTime gameTime)
    {
        // Don't update if scene isn't loaded yet
        if (!IsLoaded) 
            return;
            
        // Update all game systems that implement IFixedUpdateGameSystem
        for (int i = 0; i < _fixedUpdateSystems.Length; i++)
        {
            _fixedUpdateSystems[i].FixedUpdate(gameTime);
        }
    }

    /// <summary>
    /// Notifies all game systems that implement the IPausableGameSystem interface
    /// that the application has been paused or resumed.
    /// Scenes that own audio or other pausable resources should override this method
    /// and call <c>base.OnApplicationPause(paused)</c> to propagate to game systems.
    /// </summary>
    /// <param name="paused">True when the application is being paused, false when resuming.</param>
    public virtual void OnApplicationPause(bool paused)
    {
        // Don't notify if scene isn't loaded yet
        if (!IsLoaded)
            return;

        // Notify all game systems that implement IPausableGameSystem
        for (int i = 0; i < _pausableSystems.Length; i++)
        {
            _pausableSystems[i].OnApplicationPause(paused);
        }
    }

    /// <summary>
    /// Draws all game systems that implement the IDrawGameSystem interface.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    /// <param name="spriteBatch">The SpriteBatch used for drawing.</param>
    /// <remarks>This method is called to render the scene.</remarks>
    public virtual void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        // Don't draw if scene isn't loaded yet
        if (!IsLoaded) 
            return;
            
        // Draw all game systems that implement IDrawGameSystem
        for (int i = 0; i < _drawSystems.Length; i++)
        {
            _drawSystems[i].Draw(gameTime, spriteBatch);
        }
    }

    /// <summary>
    /// Draws the scene's screen-space GUI (entities under a screen-space
    /// <see cref="CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn.CanvasComponent"/>)
    /// in its own identity-matrix batch. Kept separate from <see cref="Draw"/> so the game loop
    /// can run it after the render pipeline's post passes — full-screen overlays dim the world
    /// but never the HUD. No-op when the scene isn't loaded or has no entity system.
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch used to draw the GUI.</param>
    /// <param name="transform">Optional transform mapping logical GUI coordinates to the backbuffer.</param>
    public void DrawScreenSpaceGui(SpriteBatch spriteBatch, Matrix? transform = null)
    {
        if (!IsLoaded)
            return;

        foreach (var system in _gameSystems.Values)
        {
            if (system is EntitySystem entitySystem)
                entitySystem.DrawScreenSpaceGui(spriteBatch, transform);
        }
    }

    /// <summary>
    /// Unloads the scene and performs any necessary cleanup.
    /// This method should be called when the scene is unloaded by the SceneManager.
    /// </summary>
    /// <remarks>This method is called when the scene is unloaded by the SceneManager.</remarks>
    public virtual void Unload()
    {
        // Unload all game systems and perform any necessary cleanup, in REVERSE
        // registration order: teardown mirrors setup. EntitySystem (which destroys
        // entities and lets their components clean up against the physics world)
        // must run before PhysicsEngine (which clears the world) — disposing in
        // registration order crashed RigidbodyComponent.OnDetach on a cleared world.
        var systems = _gameSystems.Values.ToList();
        for (int i = systems.Count - 1; i >= 0; i--)
        {
            if (systems[i] is IDisposable disposableSystem)
            {
                disposableSystem.Dispose();
            }
        }

        _gameSystems.Clear();
        _updateSystems = Array.Empty<IUpdateGameSystem>();
        _drawSystems = Array.Empty<IDrawGameSystem>();
        _fixedUpdateSystems = Array.Empty<IFixedUpdateGameSystem>();
        _pausableSystems = Array.Empty<IPausableGameSystem>();
        
        IsLoaded = false;
        IsLoading = false;
        _loadingProgress = 0f;
    }
}
