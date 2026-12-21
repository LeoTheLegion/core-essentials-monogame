using System.Runtime.Versioning;
using MonoGame.Runtime.Browser.WebGL2;

namespace CoreEssentials.Playground.Web;

[SupportedOSPlatform("browser")]
internal static class Program
{
    private static async Task Main()
    {
        var game = new WebGame();
        game.Graphics.PreferredBackBufferWidth = 1280;
        game.Graphics.PreferredBackBufferHeight = 720;
        game.Graphics.ApplyChanges();

        // Boot purely from data files: manifest first, then the loading scene, then
        // the manifest's startup scene (the first <GameScenes> entry). The desktop
        // head's --scene/--run-for CLI harness lives in the shared
        // SceneLaunchOptionsParser; web has no command line, so it always boots
        // the default scene.
        game.SceneManager.SetManifestAsset("scenes.xml");
        game.SceneManager.SetLoadingScene("Scenes/loading.xml");
        game.SceneManager.LoadScene((string?)null);

        await BrowserGame.RunAsync(game);
    }
}
