using CoreEssentials.Assets;
using CoreEssentials.Debugging;
using CoreEssentials.Inputs;
using CoreEssentials.GameSystems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Linq;
using System.Collections.Generic;
using System;
using CoreEssentials.Scenes;
using CoreEssentials.Coroutines;
using CoreEssentials.Audio;
using CoreEssentials.Timing;
using CoreEssentials.Rendering;

namespace CoreEssentials
{
    /// <summary>
    /// Base abstract class for MonoGame applications that provides a structured framework with game systems management,
    /// fixed update timing, diagnostics, input handling, and GUI integration.
    /// </summary>
    public class MainGame : Game
    {
        private readonly GraphicsDeviceManager _graphics;

        /// <summary>
        /// The <see cref="SpriteBatch"/> used for drawing 2D sprites and textures.
        /// </summary>
        protected SpriteBatch? _spriteBatch;

        /// <summary>
        /// The time interval in milliseconds between fixed update calls (set at 50 FPS).
        /// </summary>
        private const float FIXED_UPDATE_MS = 1000f / 50;

        /// <summary>
        /// Accumulated time since the last fixed update.
        /// </summary>
        private float _fixedUpdateTime;

        private Point _windowedBackBufferSize = new Point(1920, 1080);

        /// <summary>
        /// Optional auto-exit timer. When set, the game closes itself once the deadline is reached,
        /// enabling unattended smoke-runs of a scene. Null (the default) means run indefinitely.
        /// </summary>
        private AutoExitTimer? _autoExitTimer;

        /// <summary>
        /// When true, window focus changes do not pause/resume the game's systems — so audio keeps
        /// playing even when the window is unfocused. Set for unattended smoke-runs where the window
        /// may never hold foreground. False (the default) preserves normal focus-pause behavior.
        /// </summary>
        private bool _ignoreFocusForPause;

        /// <summary>
        /// Optional one-shot screenshot: once elapsed game time passes <see cref="_captureDelaySeconds"/>,
        /// the next drawn frame is read back from the GPU backbuffer and written as a PNG to
        /// <see cref="_capturePath"/>. Null (the default) means no capture. Gated on elapsed time so
        /// the shot lands after the loading screen has swapped in the target scene, and captured via
        /// <c>GetBackBufferData</c> because GDI-style window captures return black for DirectX swap chains.
        /// </summary>
        private string? _capturePath;

        /// <summary>Elapsed game-time delay (seconds) before the one-shot capture fires.</summary>
        private double _captureDelaySeconds = 3.0;

        /// <summary>Whether the one-shot capture has already been taken.</summary>
        private bool _captureTaken;

        /// <summary>
        /// Gets the GraphicsDeviceManager for this game.
        /// </summary>
        public GraphicsDeviceManager Graphics => _graphics;

        /// <summary>Gets or sets the logical render resolution the scene, post-passes and GUI draw into before being scaled to the window.</summary>
        public Point RenderResolution { get; set; } = new Point(1280, 720);

        /// <summary>Gets or sets how the logical render target is scaled to fit the window.</summary>
        public ScalingMode ScalingMode { get; set; } = ScalingMode.Fit;

        /// <summary>
        /// Gets the <see cref="SceneManager"/> responsible for managing game scenes.
        /// </summary>
        public SceneManager SceneManager { get; private set; }

        /// <summary>
        /// Enables an opt-in auto-exit: once the given number of seconds of elapsed game time has
        /// passed, the game calls <see cref="Game.Exit"/> and the process terminates. This is intended for
        /// unattended smoke-runs (e.g., launching a scene from the command line and letting it run for a
        /// few seconds). When never called, the game runs indefinitely exactly as before.
        /// </summary>
        /// <param name="seconds">How long (in seconds) to keep running before auto-exiting. Must be positive.</param>
        public void EnableAutoExit(double seconds)
        {
            _autoExitTimer = new AutoExitTimer(seconds);
        }

        /// <summary>
        /// Enables ignoring window focus changes for pausing purposes: when the window loses or gains
        /// focus, the game will NOT pause or resume its systems. This keeps audio (and other
        /// focus-paused systems) running during unattended smoke-runs where the window may never hold
        /// foreground. No-op to call multiple times; the default behavior is preserved until called.
        /// </summary>
        public void EnableIgnoreFocusForPause()
        {
            _ignoreFocusForPause = true;
        }

        /// <summary>
        /// Enables a one-shot screenshot: once <paramref name="delaySeconds"/> of elapsed game time
        /// has passed, the next drawn frame is read back from the GPU backbuffer and written as a
        /// PNG to <paramref name="path"/>. Intended for unattended scene review (e.g., cycling every
        /// scene and capturing a settled frame for inspection). The delay lets the loading screen
        /// finish and the target scene settle before the shot. When never called, the game loop is
        /// untouched. A capture failure logs to the console and never aborts the run.
        /// </summary>
        /// <param name="path">Where to write the PNG.</param>
        /// <param name="delaySeconds">Elapsed game time (seconds) before capturing. Must be non-negative.</param>
        public void EnableFrameCapture(string path, double delaySeconds = 3.0)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Capture path must be a non-empty file path.", nameof(path));
            if (delaySeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(delaySeconds), "Capture delay must be non-negative.");

            _capturePath = path;
            _captureDelaySeconds = delaySeconds;
            _captureTaken = false;
        }

        /// <summary>
        /// Writes the current backbuffer to <see cref="_capturePath"/> when the capture is enabled,
        /// due, and not yet taken. No-op otherwise.
        /// </summary>
        private void CaptureFrameIfDue(GameTime gameTime)
        {
            if (_capturePath == null || _captureTaken || gameTime.TotalGameTime.TotalSeconds < _captureDelaySeconds)
                return;

            _captureTaken = true;
            try
            {
                // Capture the logical target, not the scaled backbuffer.
                var target = RenderPipeline.SceneTarget;
                if (target == null)
                    return;
                var pixels = new Color[target.Width * target.Height];
                target.GetData(pixels);
                using var temporary = new Texture2D(GraphicsDevice, target.Width, target.Height, false, SurfaceFormat.Color);
                temporary.SetData(pixels);
                using var stream = System.IO.File.Create(_capturePath);
                temporary.SaveAsPng(stream, target.Width, target.Height);
                Console.WriteLine($"[MainGame] Captured frame to '{_capturePath}' ({target.Width}x{target.Height}).");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MainGame] Frame capture failed: {ex.GetType().Name}: {ex.Message}");
            }
        }

        /// <summary>
        /// Initializes a new instance of the MainGame class.
        /// Sets up the graphics device manager with default settings and configures the content directory.
        /// </summary>
        public MainGame()
        {
            _graphics = new GraphicsDeviceManager(this);
            _graphics.PreferMultiSampling = false;
            _graphics.PreferredBackBufferWidth = 1920;
            _graphics.PreferredBackBufferHeight = 1080;

            _graphics.ApplyChanges();
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
            
            SceneManager = new SceneManager(this);
        }

        /// <summary>
        /// Initializes the game. Sets up the escape key to exit the game.
        /// </summary>
        protected override void Initialize()
        {
            Window.AllowUserResizing = true;

            Input.Keyboard.KeyPressed += (sender, args) =>
            {
                if (args.Key == Keys.Escape)
                    this.Exit();
                else if (args.Key == Keys.F11)
                    ToggleFullScreen();
            };

            base.Initialize();
        }

        private void ToggleFullScreen()
        {
            if (_graphics.IsFullScreen)
            {
                _graphics.PreferredBackBufferWidth = _windowedBackBufferSize.X;
                _graphics.PreferredBackBufferHeight = _windowedBackBufferSize.Y;
                _graphics.IsFullScreen = false;
            }
            else
            {
                _windowedBackBufferSize = new Point(_graphics.PreferredBackBufferWidth, _graphics.PreferredBackBufferHeight);
                var displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
                _graphics.PreferredBackBufferWidth = displayMode.Width;
                _graphics.PreferredBackBufferHeight = displayMode.Height;
                _graphics.IsFullScreen = true;
            }

            _graphics.ApplyChanges();
        }

        /// <summary>
        /// Called when the game window loses focus.
        /// Fires app-wide pause so all <see cref="IPausableGameSystem"/> instances can suspend work.
        /// </summary>
        /// <param name="sender">The game instance.</param>
        /// <param name="args">The event arguments.</param>
        protected override void OnDeactivated(object sender, EventArgs args)
        {
            base.OnDeactivated(sender, args);

            // Focus-pause is suppressed for unattended runs (e.g. --no-focus-pause), so audio keeps
            // playing even when the window loses foreground.
            if (_ignoreFocusForPause)
                return;

            SceneManager.OnApplicationPause(true);
        }

        /// <summary>
        /// Called when the game window regains focus.
        /// Fires app-wide resume so all <see cref="IPausableGameSystem"/> instances can resume work.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="args">The event args.</param>
        protected override void OnActivated(object sender, EventArgs args)
        {
            base.OnActivated(sender, args);

            // Mirror OnDeactivated: when focus-pause is suppressed we never paused, so there is
            // nothing to resume.
            if (_ignoreFocusForPause)
                return;

            SceneManager.OnApplicationPause(false);
        }

        /// <summary>
        /// Loads game content and initializes systems. 
        /// This includes setting up the SpriteBatch, AssetManager, GUI, debugging tools, and game systems.
        /// </summary>
        protected override void LoadContent()
        {

            _spriteBatch = new SpriteBatch(GraphicsDevice);

            IContentManager contentManagerWrapper = new ContentManagerWrapper(Content);

            AssetManager.Init(contentManagerWrapper);

            // Optional declarative render config (Content/Config/RenderConfig.xml); fall back to
            // the code defaults (1280x720, Fit) when the file is missing or invalid.
            try
            {
                var renderConfig = RenderConfig.LoadFromAsset("Config/RenderConfig.xml");
                RenderResolution = renderConfig.RenderResolution;
                ScalingMode = renderConfig.ScalingMode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MainGame] RenderConfig.xml not loaded, using defaults: {ex.Message}");
            }

            // GUI is entity-focused: CanvasComponent/LabelComponent/ButtonComponent draw
            // through EntitySystem (screen-space pass), so no GUI engine is initialized
            // here. The legacy widget-based GUIManager/StickyLog boot is retired — see
            // Phase 4 of the entity-GUI work for their removal.
        }

        /// <summary>
        /// Updates the game state. This method runs the update logic for all game systems and handles fixed update timing.
        /// </summary>
        /// <param name="gameTime">Provides a snapshot of timing values.</param>
        protected override void Update(GameTime gameTime)
        {
            Time.SetDeltaTime((float)gameTime.ElapsedGameTime.TotalMilliseconds);
            Debug.baseGameDiagnostics.UpdateBegin();

            Input.Update(gameTime);

            // Update all active coroutines
            CoroutineManager.Update(gameTime);

            _fixedUpdateTime += (float)gameTime.ElapsedGameTime.TotalMilliseconds;

            if (_fixedUpdateTime >= FIXED_UPDATE_MS)
            {
                Debug.baseGameDiagnostics.FixedUpdateEnd();
                Debug.baseGameDiagnostics.FixedUpdateBegin();

                SceneManager.FixedUpdate(gameTime);

                _fixedUpdateTime -= FIXED_UPDATE_MS;

            }            
            
            SceneManager.Update(gameTime);    

            AudioManager.Instance.Update(gameTime);
            
            Debug.StickyLog.Update(gameTime);

            // Opt-in auto-exit (smoke-run): only ticks when a deadline was set, so the default
            // game loop is untouched. When the duration elapses, close the game cleanly.
            if (_autoExitTimer != null)
            {
                _autoExitTimer.Tick((float)gameTime.ElapsedGameTime.TotalMilliseconds);
                if (_autoExitTimer.IsExpired)
                    this.Exit();
            }

            base.Update(gameTime);

            Debug.baseGameDiagnostics.UpdateEnd();
        }

        /// <summary>
        /// Renders the game. This method runs the drawing code for all game systems and renders the GUI.
        /// </summary>
        /// <param name="gameTime">Provides a snapshot of timing values.</param>
        protected override void Draw(GameTime gameTime)
        {
            if (_spriteBatch == null)
                return;

            Debug.baseGameDiagnostics.DrawBegin();

            // Everything renders into the logical-size target; the backbuffer is only cleared
            // and blitted to in EndProcessPass. Sync the pipeline with the current settings.
            RenderPipeline.SetLogicalSize(RenderResolution, ScalingMode);
            RenderPipeline.BeginLogicalPass(GraphicsDevice);

            // Pre pass: ordered setup actions (e.g. camera setup) run before the scene. No-op when none
            // are registered, so the default game loop is untouched.
            RenderPipeline.DrawPrePasses(gameTime);

            // Process pass: render the scene (world-space entities) into the logical target.
            SceneManager.Draw(gameTime, _spriteBatch);

            // Entity-based debug overlay, drawn with the scene in the process pass.
            Debug.StickyLog.Draw(_spriteBatch);

            // Post pass: full-screen shader passes registered via the render pipeline. No-op when
            // none are registered, so the default game loop is untouched.
            RenderPipeline.DrawPostPasses(gameTime, _spriteBatch);

            RenderPipeline.EndProcessPass(_spriteBatch);

            // Screen-space GUI directly to the backbuffer, scaled from logical coordinates:
            // full-screen overlays dim the world but never the HUD, and the HUD stays crisp
            // at any window size. GUI geometry stays in logical coordinates.
            var viewport = GraphicsDevice.Viewport;
            var uiTransform = DisplayScaling.GetUiTransform(
                RenderResolution.X, RenderResolution.Y, viewport.Width, viewport.Height, ScalingMode);
            SceneManager.DrawScreenSpaceGui(_spriteBatch, uiTransform);

            CaptureFrameIfDue(gameTime);

            base.Draw(gameTime);

            Debug.baseGameDiagnostics.DrawEnd();
        }
    }
}