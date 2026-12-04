using UnityEngine;
using UnityEngine.UI;

/// <summary>Brick colors, and the home-screen artwork.</summary>
public static class BrickArt
{
    public static readonly Color Field = new Color32(232, 240, 250, 255);
    public static readonly Color Ball = ArcadeTheme.Text;
    public static readonly Color Paddle = new Color32(150, 200, 184, 255);

    private static readonly Color[] RowColors =
    {
        new Color32(244, 160, 176, 255), new Color32(248, 190, 150, 255), new Color32(246, 214, 128, 255),
        new Color32(170, 216, 164, 255), new Color32(158, 200, 236, 255), new Color32(196, 178, 232, 255)
    };

    public static Color RowColor(int row) => RowColors[row % RowColors.Length];

    public static Image Box(Transform parent, string name, Color color, float x, float y, float width, float height,
                            float radius)
    {
        var box = UiFactory.CreateImage(parent, name, color, radius);
        UiFactory.Place(box.rectTransform, x, y, width, height);
        return box;
    }

    public static void Draw(RectTransform area)
    {
        Box(area, "Field", Field, 0, 0, 400, 280, 32f);
        for (int row = 0; row < 3; row++)
            for (int column = 0; column < 5; column++)
                if (row < 2 || column % 2 == 0)
                    Box(area, "Brick", RowColor(row * 2), 22 + column * 72, 24 + row * 42, 68, 36, 12f);
        Box(area, "Ball", Ball, 224, 176, 36, 36, 18f);
        Box(area, "Paddle", Paddle, 130, 228, 150, 30, 15f);
    }
}
