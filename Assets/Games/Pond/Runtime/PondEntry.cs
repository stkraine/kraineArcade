using UnityEngine;

/// <summary>Adds Pond Hop to the arcade.</summary>
public static class PondEntry
{
    public const string Id = "PondHop";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Pond Hop",
        Category = GameCategory.Arcade,
        BestLabel = crossings => crossings == 0 ? "Not played yet" : "Crossings  " + crossings,
        DrawArt = PondArt.Draw,
        Launch = host => host.AddComponent<PondGameController>()
    });
}
