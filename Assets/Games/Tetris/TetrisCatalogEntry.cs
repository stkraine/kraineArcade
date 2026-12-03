using UnityEngine;

/// <summary>Adds Tetris to the home screen, only in builds that define KARCADE_TETRIS.</summary>
public static class TetrisCatalogEntry
{
    public const string SceneName = "Tetris";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(
        new GameInfo { Id = "Tetris", Title = "Tetris", Scene = SceneName, DrawArt = TetrisArt.Draw });
}
