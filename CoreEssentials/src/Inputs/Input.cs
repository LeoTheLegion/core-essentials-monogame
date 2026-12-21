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
            var viewport = game.GraphicsDevice.Viewport;
            return DisplayScaling.TryWindowToLogical(
                windowPosition, game.RenderResolution.X, game.RenderResolution.Y,
                viewport.Width, viewport.Height, game.ScalingMode, out logicalPosition);
        }
    }
}
