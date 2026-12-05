using UnityEngine;

/// <summary>Adds Solitaire to the arcade.</summary>
public static class SolitaireEntry
{
    public const string Id = "Solitaire";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Solitaire",
        Category = GameCategory.Cards,
        BestLabel = won => won == 0 ? "No wins yet" : "Won  " + won,
        DrawArt = CardArt.Draw,
        Launch = host => host.AddComponent<SolitaireGameController>()
    });
}
