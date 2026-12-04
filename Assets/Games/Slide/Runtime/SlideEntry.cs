using UnityEngine;

/// <summary>Adds Number Slide to the arcade.</summary>
public static class SlideEntry
{
    public const string Id = "Slide";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Number Slide",
        Category = GameCategory.Puzzle,
        LowerScoreIsBetter = true,
        BestLabel = moves => moves == 0 ? "Not solved yet" : "Best  " + moves + " moves",
        DrawArt = DrawArt,
        Launch = host => host.AddComponent<SlideGameController>()
    });

    private static void DrawArt(RectTransform parent)
    {
        for (int i = 0; i < 8; i++)
        {
            var color = i < 4 ? ArcadeTheme.Primary : ArcadeTheme.Control;
            var tile = UiFactory.CreateImage(parent, "Tile", color, 18f);
            UiFactory.Place(tile.rectTransform, 62 + i % 3 * 94, 2 + i / 3 * 94, 88, 88);
            UiFactory.Stretch(UiFactory.CreateText(tile.transform, (i + 1).ToString(), 56, ArcadeTheme.Text)
                .rectTransform);
        }
    }
}
