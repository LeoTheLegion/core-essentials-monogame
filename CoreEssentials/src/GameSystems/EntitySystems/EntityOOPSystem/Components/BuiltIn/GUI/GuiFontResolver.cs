using System;
using System.IO;
using CoreEssentials.Assets;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>
/// Shared font routing for GUI and scene text: prefer a TTF-backed FontStashSharp font
/// (crisp at any window size) and fall back to the baked <see cref="SpriteFont"/> when no
/// TTF is available for the asset. The TTF is resolved next to the content asset
/// (<c>Fonts/base</c> → <c>Content/Fonts/base.ttf</c>).
/// </summary>
public static class GuiFontResolver
{
    /// <summary>Resolves <paramref name="assetName"/> to a FontStashSharp font, or null when no TTF is present.</summary>
    public static FontStashGuiFont? TryResolveFontStash(string assetName, float logicalFontSize)
    {
        // ComicMonoSmall has no TTF of its own: use ComicMono.ttf at a smaller logical size.
        if (assetName.EndsWith("ComicMonoSmall", StringComparison.OrdinalIgnoreCase))
        {
            var small = TryResolveFontStash(assetName.Replace("ComicMonoSmall", "ComicMono"), 18f);
            if (small != null)
                return small;
        }

        var ttfAsset = assetName.Replace(".spritefont", ".ttf");
        if (!ttfAsset.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase))
            ttfAsset += ".ttf";

        var relative = ttfAsset.Replace('/', Path.DirectorySeparatorChar);
        var ttfFile = Path.Combine(AppContext.BaseDirectory, "Content", relative);
        if (!File.Exists(ttfFile))
        {
            // Fall back to a repo-relative location (e.g. tests run from the test bin).
            var repoFile = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "CoreEssentials.Playground", "Content", relative));
            if (!File.Exists(repoFile))
                return null;
            ttfFile = repoFile;
        }

        try
        {
            return FontStashGuiFont.FromTtfBytes(File.ReadAllBytes(ttfFile), logicalFontSize);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[GuiFontResolver] Could not load TTF font '{ttfFile}': {ex.Message}");
            return null;
        }
    }

    /// <summary>Resolves <paramref name="assetName"/> to a baked <see cref="SpriteFont"/>, or null when unloadable.</summary>
    public static SpriteFont? ResolveSpriteFont(string assetName)
        => AssetManager.LoadAsset<FontAsset>(assetName)?.Font;
}
