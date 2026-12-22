using System;
using System.Collections;
using CoreEssentials.GameSystems;

namespace CoreEssentials.Tests.GameSystems.EntitySystems.EntityOOPsystem;

public class SceneWrapper : CoreEssentials.Scenes.Scene
{
    protected override GameSystem[] LoadGameSystems() => Array.Empty<GameSystem>();

    protected override IEnumerator OnStartCoroutine()
    {
        yield break;
    }

    public void AddGameSystem(CoreEssentials.GameSystems.GameSystem system)
    {
        var method = typeof(CoreEssentials.Scenes.Scene).GetMethod("AddGameSystem",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        method!.Invoke(this, new object[] { system });
    }
}
