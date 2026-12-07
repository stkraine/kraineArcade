using UnityEngine;

/// <summary>Adds Splash Carts to the arcade.</summary>
public static class SplashEntry
{
    public const string Id = "SplashCarts";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Splash Carts",
        Category = GameCategory.Arcade,
        BestLabel = stages => stages == 0 ? "Not played yet" : "Stages  " + stages,
        DrawArt = SplashArt.Draw,
        Launch = host => host.AddComponent<SplashGameController>()
    });
}
