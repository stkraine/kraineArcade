using UnityEngine;

/// <summary>Adds Balloon Float to the arcade.</summary>
public static class BalloonEntry
{
    public const string Id = "BalloonFloat";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Balloon Float",
        Category = GameCategory.Arcade,
        BestLabel = points => points == 0 ? "Not played yet" : "Best  " + points + " points",
        DrawArt = BalloonArt.Draw,
        Launch = host => host.AddComponent<BalloonGameController>()
    });
}
