using UnityEngine;

/// <summary>Adds Marble Maze to the arcade.</summary>
public static class MarbleEntry
{
    public const string Id = "MarbleMaze";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Marble Maze",
        Category = GameCategory.Puzzle,
        BestLabel = levels => levels == 0 ? "Not played yet" : "Levels  " + levels,
        DrawArt = MarbleArt.Draw,
        Launch = host => host.AddComponent<MarbleGameController>()
    });
}
