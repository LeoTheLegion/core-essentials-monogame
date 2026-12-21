using System;
using System.Collections.Generic;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem;
using CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;
using CoreEssentials.Inputs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Debugging
{
    /// <summary>
    /// On-screen log display: a semi-transparent overlay that shows persistent
    /// key-value pairs, useful for diagnostics (FPS, entity counts, game state).
    /// Built entirely from entity components — a root entity with a screen-space
    /// <see cref="CanvasComponent"/> and a <see cref="GridComponent"/>, plus one
    /// child entity per key/value label — so it draws through the same
    /// <see cref="CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.IDrawableComponent"/> path as the rest of the GUI. No scene
    /// registration is required; <see cref="MainGame"/> pumps <see cref="Update"/>
    /// and <see cref="Draw"/> directly.
    /// </summary>
    public class StickyLog
    {
        private const string FontAssetName = "Fonts/base";
        private const float PanelWidth = 300f;
        private const float PanelHeight = 100f;

        private GameObjectEntity? _root;
        private GridComponent? _grid;
        private readonly Dictionary<string, LabelComponent> _log = new();

        /// <summary>Initializes a new instance of the <see cref="StickyLog"/> class and registers the toggle key handler.</summary>
        public StickyLog()
        {
            Input.Keyboard.KeyPressed += ToggleGUI;
        }

        /// <summary>Finalizer that unsubscribes the toggle key handler.</summary>
        ~StickyLog()
        {
            Input.Keyboard.KeyPressed -= ToggleGUI;
        }

        /// <summary>Toggles visibility when the R key is pressed.</summary>
        private void ToggleGUI(object? sender, KeyboardEventArgs e)
        {
            if (e.Key == Microsoft.Xna.Framework.Input.Keys.R)
                IsVisible = !IsVisible;
        }

        /// <summary>Gets or sets whether the log overlay is visible.</summary>
        public bool IsVisible
        {
            get => _grid?.Owner?.GetActive() ?? false;
            set
            {
                if (_root != null)
                    _root.SetActive(value);
            }
        }

        /// <summary>
        /// Builds the overlay's entity tree: a screen-space canvas root carrying a
        /// 300x100 grid with 8px spacing and a semi-transparent black background.
        /// Idempotent — calling it again rebuilds the tree from scratch.
        /// </summary>
        public void LoadGUI()
        {
            _root = new GameObjectEntity();
            _root.AddComponent(new CanvasComponent(isScreenSpace: true));
            _grid = _root.AddComponent(new GridComponent
            {
                Width = PanelWidth,
                Height = PanelHeight,
                RowSpacing = 8,
                ColumnSpacing = 8,
                BackgroundTint = new Color(0, 0, 0, 100),
            });
            _grid.ColumnProportions.AddRange(new[] { 1f, 2f });
            _root.Position = new Vector2(10, 10);
            _log.Clear();
        }

        /// <summary>Updates the grid layout from the current entry set.</summary>
        public void Update(GameTime gameTime)
        {
            _grid?.Update(gameTime);
        }

        /// <summary>
        /// Draws the grid background and every entry label. Called by
        /// <see cref="CoreEssentials.MainGame"/> after the scene render.
        /// </summary>
        public void Draw(SpriteBatch spriteBatch)
        {
            if (_root == null || !_root.GetActive())
                return;

            var target = new SpriteBatchGuiDrawTarget(spriteBatch);
            _grid?.Draw(target);

            foreach (var label in _log.Values)
                label.Draw(target);
        }

        /// <summary>
        /// Logs a key-value pair to the on-screen display. If the key already
        /// exists, its value is updated; otherwise a new entry is created.
        /// </summary>
        public void Log(string key, string value)
        {
            if (_root == null || _grid == null)
                return;

            if (_log.TryGetValue(key, out var existing))
            {
                existing.Text = value;
                return;
            }

            int row = _log.Count;

            var keyEntity = new GameObjectEntity();
            _root.AddChild(keyEntity);
            var keyLabel = keyEntity.AddComponent(new LabelComponent(key) { FontAsset = FontAssetName });
            _grid.SetRow(keyEntity, row);
            _grid.SetColumn(keyEntity, 0);

            var valueEntity = new GameObjectEntity();
            _root.AddChild(valueEntity);
            var valueLabel = valueEntity.AddComponent(new LabelComponent(value) { FontAsset = FontAssetName });
            _grid.SetRow(valueEntity, row);
            _grid.SetColumn(valueEntity, 1);

            _log[key] = valueLabel;
        }

        /// <summary>Sets the overlay's position in screen coordinates.</summary>
        public void SetPosition(Vector2 position)
        {
            if (_root != null)
                _root.Position = position;
        }

        /// <summary>Removes a specific log entry by key, shifting later rows up.</summary>
        public void Remove(string key)
        {
            if (_grid == null || !_log.TryGetValue(key, out var label))
                return;

            var owner = label.Owner;
            int row = _grid.GetRow(owner);
            if (row < 0)
            {
                _log.Remove(key);
                return;
            }

            // Remove both entities in the row (key and value) and shift rows above up.
            var toRemove = new List<Entity>();
            foreach (var child in _root!.Children)
            {
                if (_grid.GetRow(child) == row)
                    toRemove.Add(child);
            }
            foreach (var child in toRemove)
                _root.RemoveChild(child);

            foreach (var child in _root.Children)
            {
                if (_grid.GetRow(child) > row)
                    _grid.SetRow(child, _grid.GetRow(child) - 1);
            }

            _log.Remove(key);
        }

        /// <summary>Clears all log entries.</summary>
        public void Clear()
        {
            if (_root == null || _grid == null)
                return;

            foreach (var child in new List<Entity>(_root.Children))
                _root.RemoveChild(child);

            _grid.ClearAssignments();
            _log.Clear();
        }
    }
}
