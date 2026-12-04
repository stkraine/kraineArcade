using UnityEngine;

/// <summary>Adds Snack Snake to the arcade.</summary>
public static class SnakeEntry
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = "Snake",
        Title = "Snack Snake",
        Category = GameCategory.Arcade,
        DrawArt = SnakeArt.Draw,
        Launch = host => host.AddComponent<SnakeGameController>()
    });
}
