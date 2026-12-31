using System;
using System.Xml.Serialization;
using System.IO;
using System.Collections.Generic;
using CoreEssentials.Utils;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Assets;

/// <summary>
/// Represents a unified drawable sprite asset backed by either a single texture
/// (<c>texture2d</c> source, one frame) or a sprite sheet (<c>spritesheet</c> source, N frames).
/// A static sprite is simply a one-frame sprite; an animated sprite is an N-frame sprite with a
/// frame sequence and frame rate. Per-entity playback is handled by
/// <see cref="AnimationState"/> / <c>AnimationComponent</c>.
/// </summary>
public class Sprite : Asset
{
    private const string SourceTypeSpriteSheet = "spritesheet";
    private const string MetadataNotLoadedMessage = "Sprite metadata is not loaded.";

    /// <summary>
    /// Gets the underlying texture asset for this sprite.
    /// For a <c>texture2d</c> sprite this is its texture; for a spritesheet sprite it is the
    /// sheet's texture, so sheet-backed entities still group into z-layer batches. Null when
    /// the sprite (or its sheet) is not loaded yet.
    /// Used for instanced rendering/batching optimization.
    /// </summary>
    public Texture2DAsset? Texture => TestTexture ?? TestSpriteSheet?.TextureAsset;

    /// <summary>
    /// Gets the underlying SpriteSheet used by this sprite, or null for a <c>texture2d</c> sprite.
    /// </summary>
    public SpriteSheet? SpriteSheet => TestSpriteSheet;

    /// <summary>
    /// Gets the total number of frames in this sprite's sequence.
    /// A <c>texture2d</c> sprite has a single frame.
    /// </summary>
    public int FrameCount => TestFrames?.Length ?? 0;

    /// <summary>
    /// Gets the frame rate in seconds per frame (i.e. 1 / frames-per-second).
    /// </summary>
    public float FrameRate => TestFrameRate;

    /// <summary>
    /// Gets the array of sprite-sheet frame indices used by this sprite's sequence.
    /// </summary>
    public int[]? Frames => TestFrames;

    /// <summary>
    /// Gets the size of a single frame of this sprite.
    /// </summary>
    public Vector2 SpriteSize => GetSize();

    /// <summary>
    /// Initializes a new instance of the Sprite class.
    /// </summary>
    /// <param name="name">The name of the sprite asset to load.</param>
    public Sprite(string name) : base(name)
    {
    }

    private void LoadFromXml(string name)
    {
        var xml = AssetManager.LoadAsset<XMLAsset>(name);
        if (xml == null)
        {
            throw new ArgumentNullException(nameof(name), "XML data cannot be null.");
        }

        try
        {
            if (xml.XMLContent == null)
                throw new InvalidOperationException("XML content is missing.");

            var xmlData = SafeXml.DeserializeWithNamespaces(typeof(SpriteDataXml), xml.XMLContent,
                    "https://schemas.coreessentials.monogame/2025/sprite",
                    "http://schemas.coreessentials.monogame/2025/sprite") as SpriteDataXml
                ?? throw new InvalidOperationException("Failed to deserialize sprite metadata.");

            // Convert XML data to SpriteMeta format. PixelsPerUnit maps source pixels to
            // game units (world size = source pixels / PixelsPerUnit); omitted or <= 0
            // falls back to 1, so native pixels are game units.
            TestMetaData = new SpriteMeta
            {
                SourceType = xmlData.SourceType,
                Source = xmlData.Source,
                PixelsPerUnit = xmlData.PixelsPerUnit is float ppu && ppu > 0f ? ppu : 1f,
                Origin = xmlData.Origin != null ? new Origin
                {
                    X = xmlData.Origin.X,
                    Y = xmlData.Origin.Y
                } : new Origin
                {
                    X = 0,
                    Y = 0
                },
                Frames = xmlData.Frames,
                FrameRate = xmlData.FrameRate,
                Frame = xmlData.Frame
            };
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to deserialize XML sprite metadata: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Draws the first frame of the sprite at the specified position.
    /// </summary>
    public void Draw(SpriteBatch spriteBatch, Vector2 position, Color color, float rotation, SpriteEffects effects, float layerDepth)
    {
        Draw(spriteBatch, position, color, rotation, Vector2.One, effects, layerDepth);
    }

    /// <summary>
    /// Draws the first frame of the sprite at the specified position with the given scale.
    /// </summary>
    public void Draw(SpriteBatch spriteBatch, Vector2 position, Color color, float rotation, Vector2 scale, SpriteEffects effects, float layerDepth)
    {
        DrawFrame(spriteBatch, position, 0, color, new SpriteDrawOptions(rotation, scale, effects, layerDepth));
    }

    /// <summary>
    /// Draws the first frame of the sprite at the specified position with a uniform scale.
    /// </summary>
    public void Draw(SpriteBatch spriteBatch, Vector2 position, Color color, float rotation, float scale, SpriteEffects effects, float layerDepth)
    {
        Draw(spriteBatch, position, color, rotation, new Vector2(scale, scale), effects, layerDepth);
    }

    /// <summary>
    /// Draws a specific frame of the sprite at the specified position.
    /// For a <c>texture2d</c> sprite the frame index is ignored (single frame).
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch used for drawing.</param>
    /// <param name="position">The position to draw the sprite at.</param>
    /// <param name="frameIndex">The index of the frame in the sprite's sequence to draw.</param>
    /// <param name="color">The color to tint the sprite with.</param>
    /// <param name="rotation">The rotation angle of the sprite in radians.</param>
    /// <param name="effects">Sprite effects like flipping horizontally or vertically.</param>
    /// <param name="layerDepth">The layer depth to draw the sprite at (0 to 1).</param>
    public void DrawFrame(SpriteBatch spriteBatch, Vector2 position, int frameIndex, Color color,
                        float rotation = 0f, SpriteEffects effects = SpriteEffects.None, float layerDepth = 0f)
    {
        DrawFrame(spriteBatch, position, frameIndex, color, new SpriteDrawOptions(rotation, null, effects, layerDepth));
    }

    /// <summary>
    /// Draws a specific frame of the sprite at the specified position with the given draw options.
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch used for drawing.</param>
    /// <param name="position">The position to draw the sprite at.</param>
    /// <param name="frameIndex">The index of the frame in the sprite's sequence to draw.</param>
    /// <param name="color">The color to tint the sprite with.</param>
    /// <param name="options">Rotation, scale, effects, and layer depth. A <c>null</c> <see cref="SpriteDrawOptions.Scale"/> means <see cref="Vector2.One"/>.</param>
    /// <exception cref="InvalidOperationException">Thrown when metadata is not loaded or the source is unknown.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the frame index is out of range.</exception>
    public void DrawFrame(SpriteBatch spriteBatch, Vector2 position, int frameIndex, Color color, SpriteDrawOptions options)
    {
        Vector2 scale = options.Scale ?? Vector2.One;

        if (TestMetaData == null)
        {
            throw new InvalidOperationException(MetadataNotLoadedMessage);
        }

        switch (TestMetaData.SourceType)
        {
            case "texture2d":
                DrawTexture2DFrame(spriteBatch, position, color, options.Rotation, scale, options.Effects, options.LayerDepth);
                break;

            case SourceTypeSpriteSheet:
                if (TestSpriteSheet == null)
                    throw new InvalidOperationException("SpriteSheet is null");
                if (TestFrames == null || TestFrames.Length == 0)
                    throw new InvalidOperationException("Sprite frames array is empty");
                if (frameIndex < 0 || frameIndex >= TestFrames.Length)
                    throw new ArgumentOutOfRangeException(nameof(frameIndex), $"Frame index {frameIndex} is out of range (0-{TestFrames.Length - 1})");

                Rectangle sourceRect = TestSpriteSheet.GetFrame(TestFrames[frameIndex]);
                // Game-unit geometry is source pixels divided by PixelsPerUnit. The
                // SpriteBatch origin is in source-pixel coordinates, so the sheet's
                // FrameOrigin is passed unchanged and PPU only scales the draw.
                float pixelsPerUnit = EffectivePixelsPerUnit;

                spriteBatch.Draw(
                    TestSpriteSheet.Texture,
                    position,
                    sourceRect,
                    color,
                    options.Rotation,
                    TestSpriteSheet.FrameOrigin,
                    scale / pixelsPerUnit,
                    options.Effects,
                    options.LayerDepth);
                break;

            default:
                throw new InvalidOperationException($"Unknown source type: {TestMetaData.SourceType}");
        }
    }

    /// <summary>
    /// Draws the single texture2d frame.
    /// </summary>
    private void DrawTexture2DFrame(SpriteBatch spriteBatch, Vector2 position, Color color,
        float rotation, Vector2 scale, SpriteEffects effects, float layerDepth)
    {
        if (TestTexture == null)
            throw new InvalidOperationException("Texture2D is null");
        if (TestMetaData == null)
            throw new InvalidOperationException(MetadataNotLoadedMessage);

        // Game-unit geometry is source pixels divided by PixelsPerUnit. Origin is
        // authored in source-pixel coordinates, so it is passed unchanged; the scale
        // converts it (and the whole texture) to game units.
        Vector2 textureOrigin = TestMetaData.Origin is { } origin
            ? new Vector2(origin.X, origin.Y)
            : Vector2.Zero;

        spriteBatch.Draw(TestTexture.Texture,
            position,
            null,
            color,
            rotation,
            textureOrigin,
            scale / EffectivePixelsPerUnit,
            effects,
            layerDepth);
    }

    /// <summary>
    /// Gets the size of a single frame of the sprite in game units: source pixels
    /// divided by <see cref="SpriteMeta.PixelsPerUnit"/> (Unity-style PPU).
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when metadata is not loaded
    /// or a <c>texture2d</c> sprite has no texture loaded yet.</exception>
    public virtual Vector2 GetSize()
    {
        if (TestMetaData == null)
        {
            throw new InvalidOperationException(MetadataNotLoadedMessage);
        }
        if (TestMetaData.SourceType == SourceTypeSpriteSheet && TestSpriteSheet != null)
        {
            return TestSpriteSheet.GetFrameSize() / EffectivePixelsPerUnit;
        }
        if (TestTexture == null)
        {
            throw new InvalidOperationException("Texture2D is null");
        }
        return new Vector2(TestTexture.Width, TestTexture.Height) / EffectivePixelsPerUnit;
    }

    /// <summary>
    /// Gets the origin (pivot) of a single frame of this sprite in game units
    /// (source-pixel origin divided by <see cref="SpriteMeta.PixelsPerUnit"/>).
    /// This is the point that is placed at the draw position, so the top-left corner of the
    /// rendered sprite sits at <c>position - origin * scale</c>.
    /// </summary>
    /// <returns>A Vector2 containing the origin in game units, or <see cref="Vector2.Zero"/> when no origin is defined.</returns>
    public virtual Vector2 GetOrigin()
    {
        if (TestMetaData == null)
        {
            throw new InvalidOperationException(MetadataNotLoadedMessage);
        }
        if (TestMetaData.SourceType == SourceTypeSpriteSheet && TestSpriteSheet != null)
        {
            return TestSpriteSheet.FrameOrigin / EffectivePixelsPerUnit;
        }
        if (TestMetaData.Origin == null)
        {
            return Vector2.Zero;
        }
        return new Vector2(TestMetaData.Origin.X, TestMetaData.Origin.Y) / EffectivePixelsPerUnit;
    }

    /// <summary>
    /// PixelsPerUnit from the loaded metadata, guarded so test-seeded metadata that
    /// predates PPU (or an invalid value) behaves as 1 instead of dividing by zero.
    /// </summary>
    private float EffectivePixelsPerUnit =>
        TestMetaData is { PixelsPerUnit: float ppu } && ppu > 0f ? ppu : 1f;

    /// <summary>
    /// Loads the sprite asset, including its metadata and associated texture or sprite sheet.
    /// </summary>
    /// <param name="contentManager">The content manager to use for loading.</param>
    public override void Load(IContentManager contentManager)
    {
        if (contentManager == null)
        {
            throw new ArgumentNullException(nameof(contentManager));
        }

        string extension = Path.GetExtension(Name);
        if (extension.Equals(".xml", StringComparison.OrdinalIgnoreCase))
        {
            LoadFromXml(Name);
        }
        else
        {
            throw new InvalidOperationException($"Unsupported sprite data format: {extension}. Use .xml format");
        }

        if (TestMetaData == null)
        {
            throw new InvalidOperationException(MetadataNotLoadedMessage);
        }
        if (TestMetaData.SourceType == null)
        {
            throw new InvalidOperationException("Sprite metadata source type cannot be null.");
        }

        // Build the frame sequence and frame rate before loading the source.
        BuildFrameSequence();

        switch (TestMetaData.SourceType)
        {
            case "texture2d":
                if (TestMetaData.Source == null)
                    throw new InvalidOperationException("Sprite metadata source cannot be null for texture2d.");
                TestTexture = AssetManager.LoadAsset<Texture2DAsset>(TestMetaData.Source);
                break;
            case SourceTypeSpriteSheet:
                if (TestMetaData.Source == null)
                    throw new InvalidOperationException("Sprite metadata source cannot be null for spritesheet.");
                TestSpriteSheet = AssetManager.LoadAsset<SpriteSheet>(TestMetaData.Source);
                break;
            default:
                throw new InvalidOperationException($"Unknown source type: {TestMetaData.SourceType}");
        }
    }

    /// <summary>
    /// Builds the frame sequence and frame rate from the loaded metadata.
    /// <list type="bullet">
    /// <item><c>texture2d</c> → single frame (index 0).</item>
    /// <item><c>spritesheet</c> → explicit <c>Frames</c> list, else a single <c>Frame</c>, else frame 0.</item>
    /// </list>
    /// </summary>
    private void BuildFrameSequence()
    {
        // Frame rate: XML stores frames-per-second; store seconds-per-frame.
        float fps = 10f;
        if (TestMetaData!.FrameRate != null && float.TryParse(TestMetaData.FrameRate, out float parsed) && parsed > 0)
        {
            fps = parsed;
        }
        TestFrameRate = 1f / fps;

        if (TestMetaData.SourceType == "texture2d")
        {
            TestFrames = new int[] { 0 };
            return;
        }

        // spritesheet
        List<int> framesList = new List<int>();
        if (!string.IsNullOrEmpty(TestMetaData.Frames))
        {
            foreach (var frameString in TestMetaData.Frames.Split(','))
            {
                if (int.TryParse(frameString.Trim(), out int frameIndex))
                    framesList.Add(frameIndex);
            }
        }

        if (framesList.Count == 0)
        {
            // Fall back to a single explicit frame, or frame 0.
            framesList.Add(TestMetaData.Frame ?? 0);
        }

        TestFrames = framesList.ToArray();
    }

    /// <summary>
    /// Unloads the sprite asset, including its associated texture or sprite sheet.
    /// </summary>
    public override void Unload(IContentManager contentManager)
    {
        if (TestTexture != null)
        {
            AssetManager.UnloadAsset<Texture2DAsset>(TestTexture.Name);
            TestTexture = null;
        }

        if (TestSpriteSheet != null)
        {
            AssetManager.UnloadAsset<SpriteSheet>(TestSpriteSheet.Name);
            TestSpriteSheet = null;
        }

        TestMetaData = null;
        TestFrames = null;
    }

    // Test seams: internal accessors so the test project (via InternalsVisibleTo) can drive a
    // Sprite without a GraphicsDevice or the AssetManager. Not part of the public API.
    internal SpriteMeta? TestMetaData { get; set; }
    internal int[]? TestFrames { get; set; }
    internal Texture2DAsset? TestTexture { get; set; }
    internal SpriteSheet? TestSpriteSheet { get; set; }
    internal float TestFrameRate { get; set; } = 1f / 10f;
    internal void TestBuildFrameSequence() => BuildFrameSequence();

    /// <summary>
    /// Represents the origin point of a sprite (the pivot point for rotation and positioning),
    /// in source-pixel coordinates.
    /// </summary>
    internal class Origin
    {
        public float X { get; set; }
        public float Y { get; set; }
    }

    /// <summary>
    /// Contains metadata about a sprite, loaded from XML.
    /// </summary>
    internal class SpriteMeta
    {
        public string? SourceType { get; set; }
        public string? Source { get; set; }

        /// <summary>Source pixels per game unit. World size = source pixels / PixelsPerUnit.</summary>
        public float PixelsPerUnit { get; set; } = 1f;

        public Origin? Origin { get; set; }
        public string? Frames { get; set; }
        public string? FrameRate { get; set; }
        public int? Frame { get; set; }
    }

    /// <summary>
    /// XML serializable class for the unified sprite data.
    /// Supports both <c>texture2d</c> (single frame) and <c>spritesheet</c> (N frame) sources.
    /// </summary>
    [XmlRoot("SpriteData", Namespace = "https://schemas.coreessentials.monogame/2025/sprite")]
    public class SpriteDataXml
    {
        /// <summary>The source type of the sprite ("texture2d" or "spritesheet").</summary>
        public string? SourceType { get; set; }

        /// <summary>The source asset name (a texture for texture2d, a sprite sheet for spritesheet).</summary>
        public string? Source { get; set; }

        /// <summary>
        /// Source pixels per game unit (Unity-style PPU). World size = source pixels /
        /// PixelsPerUnit. Omitted or &lt;= 0 falls back to 1 (native pixels are game units).
        /// </summary>
        [XmlElement(IsNullable = true)]
        public float? PixelsPerUnit { get; set; }

        /// <summary>The origin (pivot) of the sprite, in source-pixel coordinates.</summary>
        [XmlElement(IsNullable = true)]
        public OriginXml? Origin { get; set; }

        /// <summary>A comma-separated list of sprite-sheet frame indices for the animation sequence.</summary>
        public string? Frames { get; set; }

        /// <summary>The animation speed in frames per second (default 10).</summary>
        public string? FrameRate { get; set; }

        /// <summary>The single frame to use when no <c>Frames</c> list is provided.</summary>
        [XmlElement(IsNullable = true)]
        public int? Frame { get; set; }

        /// <summary>XML serializable class for origin data (source-pixel coordinates).</summary>
        public class OriginXml
        {
            /// <summary>Gets or sets the X coordinate of the origin.</summary>
            public float X { get; set; }

            /// <summary>Gets or sets the Y coordinate of the origin.</summary>
            public float Y { get; set; }
        }
    }
}
