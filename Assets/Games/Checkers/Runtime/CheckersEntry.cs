using UnityEngine;

/// <summary>Adds Checkers to the arcade.</summary>
public static class CheckersEntry
{
    public const string Id = "Checkers";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Checkers",
        Category = GameCategory.Board,
        BestLabel = won => won == 0 ? "No wins yet" : "Won  " + won,
        DrawArt = DrawArt,
        Launch = host => host.AddComponent<CheckersGameController>()
    });

    // A corner of the board with a few pieces and a king.
    private static void DrawArt(RectTransform parent)
    {
        var board = UiFactory.CreateImage(parent, "Board", CheckersView.LightColor, 32f);
        UiFactory.Place(board.rectTransform, 62, 2, 276, 276);
        int[] pieces = { 0, 2, 0, 2, 2, 0, 0, 0, 0, 0, 4, 0, 0, 1, 0, 1 };
        for (int i = 0; i < 16; i++)
        {
            int x = i % 4, y = i / 4;
            if ((x + y) % 2 == 1) continue;
            var square = UiFactory.CreateImage(board.transform, "Square", CheckersView.DarkColor, 8f);
            UiFactory.Place(square.rectTransform, 10 + x * 64, 10 + y * 64, 64, 64);
        }
        int[,] at = { { 1, 0, 2 }, { 3, 0, 2 }, { 0, 1, 2 }, { 2, 2, 4 }, { 1, 3, 1 }, { 3, 3, 1 } };
        for (int i = 0; i < at.GetLength(0); i++)
        {
            var disc = UiFactory.CreateImage(board.transform, "Piece", CheckersView.PlayerColor(at[i, 2]), 24f);
            UiFactory.Place(disc.rectTransform, 10 + at[i, 0] * 64 + 8, 10 + at[i, 1] * 64 + 8, 48, 48);
        }
    }
}
