using UnityEngine;

/// <summary>Adds Merge Garden to the arcade.</summary>
public static class MergeEntry
{
    public const string Id = "Merge";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Merge Garden",
        Category = GameCategory.Arcade,
        DrawArt = DrawArt,
        Launch = host => host.AddComponent<MergeGameController>()
    });

    private static void DrawArt(RectTransform parent)
    {
        var board = UiFactory.CreateImage(parent, "Board", MergeView.BoardColor, 32f);
        UiFactory.Place(board.rectTransform, 62, 2, 276, 276);
        int[] tiles = { 1, 2, 0, 3, 0, 1, 4, 2, 0, 0, 3, 1, 1, 0, 0, 5 };
        for (int i = 0; i < tiles.Length; i++)
        {
            var tile = UiFactory.CreateImage(board.transform, "Tile", tiles[i] == 0 ? MergeView.EmptyColor : MergeView.TileColor(tiles[i]), 14f);
            UiFactory.Place(tile.rectTransform, 12 + i % 4 * 64, 12 + i / 4 * 64, 58, 58);
            if (tiles[i] == 0) continue;
            UiFactory.Stretch(UiFactory.CreateText(tile.transform, (1 << tiles[i]).ToString(), tiles[i] > 3 ? 26 : 30,
                ArcadeTheme.Text).rectTransform);
        }
    }
}
