using UnityEngine;

/// <summary>Adds Reversi to the arcade.</summary>
public static class ReversiEntry
{
    public const string Id = "Reversi";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Reversi",
        Category = GameCategory.Board,
        BestLabel = won => won == 0 ? "No wins yet" : "Won  " + won,
        DrawArt = DrawArt,
        Launch = host => host.AddComponent<ReversiGameController>()
    });

    // The opening position, enlarged, on a small board.
    private static void DrawArt(RectTransform parent)
    {
        var board = UiFactory.CreateImage(parent, "Board", ReversiView.BoardColor, 32f);
        UiFactory.Place(board.rectTransform, 62, 2, 276, 276);
        int[] discs = { 0, 0, 0, 0, 0, 2, 1, 0, 0, 1, 1, 1, 0, 0, 0, 0 };
        for (int i = 0; i < discs.Length; i++)
        {
            var color = discs[i] == 0 ? ReversiView.SquareColor : ReversiView.PlayerColor(discs[i]);
            var disc = UiFactory.CreateImage(board.transform, "Disc", color, 28f);
            UiFactory.Place(disc.rectTransform, 14 + i % 4 * 64, 14 + i / 4 * 64, 56, 56);
        }
    }
}
