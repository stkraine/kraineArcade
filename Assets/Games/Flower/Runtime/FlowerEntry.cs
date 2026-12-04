using UnityEngine;

/// <summary>Adds Flower Field to the arcade.</summary>
public static class FlowerEntry
{
    public const string Id = "Flower";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => GameCatalog.Register(new GameInfo
    {
        Id = Id,
        Title = "Flower Field",
        Category = GameCategory.Puzzle,
        BestLabel = cleared => cleared == 0 ? "None cleared yet" : "Cleared  " + cleared,
        DrawArt = DrawArt,
        Launch = host => host.AddComponent<FlowerGameController>()
    });

    private static void DrawArt(RectTransform parent)
    {
        Bloom(parent, ArcadeTheme.Primary, 150, 110, 130);
        Bloom(parent, ArcadeTheme.Secondary, 120, 270, 90);
        Bloom(parent, ArcadeTheme.Control, 100, 230, 210);
    }

    private static void Bloom(RectTransform parent, Color petals, float size, float x, float y)
    {
        var flower = FlowerView.CreateFlower(parent, size, petals);
        flower.anchorMin = flower.anchorMax = new Vector2(0f, 1f);
        flower.anchoredPosition = new Vector2(x, -y);
    }
}
