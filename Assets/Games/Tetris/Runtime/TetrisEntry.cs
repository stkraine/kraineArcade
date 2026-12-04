using UnityEngine;

/// <summary>Adds Tetris to the arcade, only in builds that define KARCADE_TETRIS.</summary>
public static class TetrisEntry
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = "Tetris",
        Title = "Tetris",
        Category = GameCategory.Puzzle,
        DrawArt = TetrisArt.Draw,
        Launch = host => host.AddComponent<TetrisGameController>()
    });
}
