using UnityEngine;

/// <summary>Adds Sudoku to the arcade.</summary>
public static class SudokuEntry
{
    public const string Id = "Sudoku";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Sudoku",
        Category = GameCategory.Puzzle,
        BestLabel = solved => solved == 0 ? "Not solved yet" : "Solved  " + solved,
        DrawArt = DrawArt,
        Launch = host => host.AddComponent<SudokuGameController>()
    });

    // A small corner of a puzzle.
    private static void DrawArt(RectTransform parent)
    {
        string[] numbers = { "5", "", "2", "", "8", "", "1", "", "4" };
        for (int i = 0; i < numbers.Length; i++)
        {
            var cell = UiFactory.CreateImage(parent, "Cell", numbers[i] == "" ? ArcadeTheme.Panel : ArcadeTheme.Control, 18f);
            UiFactory.Place(cell.rectTransform, 62 + i % 3 * 94, 2 + i / 3 * 94, 88, 88);
            UiFactory.Stretch(UiFactory.CreateText(cell.transform, numbers[i], 56, ArcadeTheme.Text).rectTransform);
        }
    }
}
