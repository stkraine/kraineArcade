using UnityEngine;

/// <summary>Adds Four in a Row to the arcade.</summary>
public static class FourEntry
{
    public const string Id = "FourInARow";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Four in a Row",
        Category = GameCategory.Board,
        BestLabel = won => won == 0 ? "No wins yet" : "Won  " + won,
        DrawArt = DrawArt,
        Launch = host => host.AddComponent<FourGameController>()
    });

    // A small rack with a diagonal of four.
    private static void DrawArt(RectTransform parent)
    {
        int[] discs = { 0, 0, 0, 1, 0, 0, 1, 2, 0, 1, 2, 2, 1, 2, 2, 1 };
        for (int i = 0; i < discs.Length; i++)
        {
            var color = discs[i] == 0 ? ArcadeTheme.Panel : FourView.PlayerColor(discs[i]);
            var disc = UiFactory.CreateImage(parent, "Disc", color, 31f);
            UiFactory.Place(disc.rectTransform, 66 + i % 4 * 68, 6 + i / 4 * 68, 62, 62);
        }
    }
}
