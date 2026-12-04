using UnityEngine;

/// <summary>Adds Brick Breaker to the arcade.</summary>
public static class BrickEntry
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = "Bricks",
        Title = "Brick Breaker",
        Category = GameCategory.Arcade,
        DrawArt = BrickArt.Draw,
        Launch = host => host.AddComponent<BrickGameController>()
    });
}
