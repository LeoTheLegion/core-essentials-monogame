using CoreEssentials.Playground;

namespace CoreEssentials.Playground.Web;

/// <summary>
/// Web entry point: the shared <see cref="CoreEssentials.MainGame"/> with no
/// desktop-only setup. Rendering, scene loading and GUI all come from the core
/// and the shared Playground library.
/// </summary>
public sealed class WebGame : CoreEssentials.MainGame
{
    static WebGame()
    {
        // Force-load the shared Playground assembly: scene XML discovers
        // component types via AppDomain.CurrentDomain.GetAssemblies(), which
        // only sees assemblies already loaded. Nothing else in this head
        // references a Playground type, so without this touch the demo
        // components (TextComponent, PulsingGlowComponent, ...) would never
        // be found at scene load.
        _ = typeof(SceneLaunchOptionsParser).Assembly.FullName;
    }
}
