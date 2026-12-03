using System.Collections.Generic;

/// <summary>The games shown on the home screen. Add new games here.</summary>
public static class GameCatalog
{
    private static readonly List<GameInfo> Games = new List<GameInfo>
    {
        new GameInfo { Id = "Snake", Title = "Snack Snake", Scene = SceneNames.Snake, DrawArt = SnakeArt.Draw },
    };

    public static IReadOnlyList<GameInfo> All => Games;

    /// <summary>For optional games that are compiled separately.</summary>
    public static void Register(GameInfo game)
    {
        if (!Games.Exists(g => g.Id == game.Id)) Games.Add(game);
    }
}
