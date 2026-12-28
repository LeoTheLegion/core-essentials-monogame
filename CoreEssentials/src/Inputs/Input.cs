using CoreEssentials.Rendering;
using Microsoft.Xna.Framework;

namespace CoreEssentials.Inputs
{
    /// <summary>
    /// Provides a centralized system for handling various input methods including touch, keyboard, and mouse.
    /// This class manages input state tracking and exposes events for input changes.
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// Gets the touch input handler with events for touch gestures and interactions.
        /// This is a CoreEssentials-owned wrapper that does not require consumers to
        /// reference MonoGame.Extended namespaces.
        /// </summary>
        public static Touch Touch { private set; get; }

        /// <summary>
        /// Gets the keyboard input handler with events for key presses and releases, and polling methods.
        /// </summary>
        public static Keyboard Keyboard { private set; get; } // Changed type to CoreEssentials.Inputs.Keyboard

        /// <summary>
        /// Gets the mouse input handler with events for mouse movement and button presses,
        /// as well as polling methods. This is a CoreEssentials-owned wrapper that does not
        /// require consumers to reference MonoGame.Extended namespaces.
        /// </summary>
        public static Mouse Mouse { private set; get; }

        static Input()
        {
            Touch = new Touch(); // Changed to instantiate our new Touch wrapper class
            Keyboard = new Keyboard(); // Changed to instantiate our new Keyboard class
            Mouse = new Mouse(); // Changed to instantiate our new Mouse wrapper class
        }

        /// <summary>
        /// Updates all input handlers with the latest input states.
        /// </summary>
        /// <param name="gameTime">Provides a snapshot of timing values.</param>
        public static void Update(GameTime gameTime)
        {
            Touch.Update(gameTime);
            Keyboard.Update(gameTime); // This will now call Keyboard.Update()
            Mouse.Update(gameTime);
        }

        /// <summary>
        /// Maps a window-pixel pointer position into logical (render-resolution) coordinates using
        /// the game's current <see cref="MainGame.RenderResolution"/> and <see cref="MainGame.ScalingMode"/>.
        /// Returns false when the point falls in a letterbox/pillarbox bar. Central place for
        /// pointer mapping: GUI hit-testing and other logical-space consumers should use this
        /// instead of raw <see cref="Mouse.Position"/> / touch positions.
        /// </summary>
        public static bool TryWindowToLogical(Vector2 windowPosition, MainGame game, out Vector2 logicalPosition)
        {
            return DisplayScaling.TryWindowToLogical(
                windowPosition, game.RenderResolution.X, game.RenderResolution.Y,
                GetWindowWidth(game), GetWindowHeight(game), game.ScalingMode, out logicalPosition);
        }

        /// <summary>
        /// Maps a window-pixel pointer position into logical (render-resolution) coordinates given
        /// explicit sizes. This overload exists so callers (and tests) can convert without a live
        /// <see cref="MainGame"/> instance.
        /// </summary>
        /// <param name="windowPosition">Pointer position in window/canvas pixels.</param>
        /// <param name="logicalWidth">Logical render width.</param>
        /// <param name="logicalHeight">Logical render height.</param>
        /// <param name="windowWidth">Window/canvas client width in pixels.</param>
        /// <param name="windowHeight">Window/canvas client height in pixels.</param>
        /// <param name="mode">How the logical target is scaled into the window.</param>
        /// <param name="logicalPosition">The pointer position in logical coordinates when the conversion succeeds.</param>
        /// <returns>True when the pointer maps to a logical position inside the rendered area.</returns>
        public static bool TryWindowToLogical(Vector2 windowPosition, int logicalWidth, int logicalHeight, int windowWidth, int windowHeight, ScalingMode mode, out Vector2 logicalPosition)
        {
            return DisplayScaling.TryWindowToLogical(
                windowPosition, logicalWidth, logicalHeight, windowWidth, windowHeight, mode, out logicalPosition);
        }

        /// <summary>
        /// Maps the current mouse position into logical (render-resolution) game coordinates.
        /// This is the WebGL-safe pointer conversion: the raw mouse position is reported in
        /// window/canvas pixels (on the web, the canvas drawing-buffer pixels, which differ from
        /// the logical render resolution whenever the window is not exactly the render size),
        /// so consumers must convert before hit-testing against logical-space geometry.
        /// Returns false when the pointer is outside the window or inside a letterbox/pillarbox bar.
        /// </summary>
        /// <param name="game">The game providing the render resolution, scaling mode and window size.</param>
        /// <param name="logicalPosition">The pointer position in logical coordinates when the conversion succeeds.</param>
        /// <returns>True when the pointer maps to a logical position inside the rendered area.</returns>
        public static bool TryMouseToLogical(MainGame game, out Vector2 logicalPosition)
        {
            return TryWindowToLogical(Mouse.Position, game, out logicalPosition);
        }

        /// <summary>
        /// Gets the window client width used for pointer mapping. Prefers the window client bounds
        /// (the real window/canvas size, which on the web is the canvas drawing-buffer size in
        /// device pixels) and falls back to the graphics device viewport when the window has not
        /// been created yet.
        /// </summary>
        private static int GetWindowWidth(MainGame game)
        {
            var bounds = game.Window?.ClientBounds ?? Rectangle.Empty;
            return bounds.Width > 0 ? bounds.Width : game.GraphicsDevice.Viewport.Width;
        }

        /// <summary>
        /// Gets the window client height used for pointer mapping. Prefers the window client bounds
        /// (the real window/canvas size, which on the web is the canvas drawing-buffer size in
        /// device pixels) and falls back to the graphics device viewport when the window has not
        /// been created yet.
        /// </summary>
        private static int GetWindowHeight(MainGame game)
        {
            var bounds = game.Window?.ClientBounds ?? Rectangle.Empty;
            return bounds.Height > 0 ? bounds.Height : game.GraphicsDevice.Viewport.Height;
        }
    }
}
