using UnityEngine;

/// <summary>Adds Memory Match to the arcade.</summary>
public static class MemoryEntry
{
    public const string Id = "Memory";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Memory Match",
        Category = GameCategory.Cards,
        LowerScoreIsBetter = true,
        BestLabel = moves => moves == 0 ? "Not played yet" : "Best  " + moves + " moves",
        DrawArt = MemoryArt.DrawCardArt,
        Launch = host => host.AddComponent<MemoryGameController>()
    });
}
