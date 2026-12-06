using UnityEngine;

/// <summary>Adds FreeCell to the arcade.</summary>
public static class FreeCellEntry
{
    public const string Id = "FreeCell";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "FreeCell",
        Category = GameCategory.Cards,
        BestLabel = won => won == 0 ? "No wins yet" : "Won  " + won,
        DrawArt = FreeCellArt.Draw,
        Launch = host => host.AddComponent<FreeCellGameController>()
    });
}
