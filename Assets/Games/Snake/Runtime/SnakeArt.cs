using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the friendly snake and its snacks from rounded shapes.</summary>
public static class SnakeArt
{
    private static readonly Color[] Stripes =
    {
        new Color32(156, 214, 160, 255), // leaf green
        new Color32(190, 228, 160, 255), // lime
    };

    private static readonly Color Leaf = new Color32(124, 186, 120, 255);
    private static readonly Color Cheek = new Color32(246, 160, 176, 255);

    public static Color BodyColor(int index) => Stripes[index % Stripes.Length];

    public static Image Circle(Transform parent, Color color, float size)
    {
        var image = UiFactory.CreateImage(parent, "Circle", color, size / 2f);
        image.rectTransform.sizeDelta = new Vector2(size, size);
        return image;
    }

    /// <summary>Places a shape by its center, measured from the parent's center.</summary>
    public static void Center(RectTransform rect, float x, float y)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
    }

    /// <summary>A head with big eyes and rosy cheeks, looking up; rotate it to face another way.</summary>
    public static RectTransform Head(Transform parent, float size)
    {
        var head = Circle(parent, Stripes[0], size * 1.18f).rectTransform;
        for (int side = -1; side <= 1; side += 2)
        {
            var eye = Circle(head, Color.white, size * 0.44f).rectTransform;
            Center(eye, side * size * 0.25f, size * 0.2f);
            var pupil = Circle(eye, ArcadeTheme.Text, size * 0.24f).rectTransform;
            Center(pupil, 0, size * 0.05f);
            var shine = Circle(pupil, Color.white, size * 0.08f).rectTransform;
            Center(shine, size * 0.04f, size * 0.04f);
            Center(Circle(head, Cheek, size * 0.2f).rectTransform, side * size * 0.38f, -size * 0.12f);
        }
        return head;
    }

    /// <summary>0 apple, 1 orange, 2 berry.</summary>
    public static RectTransform Snack(Transform parent, int kind, float size)
    {
        var root = UiFactory.CreateRect(parent, "Snack");
        root.sizeDelta = new Vector2(size, size);
        var color = kind == 0 ? new Color32(240, 122, 128, 255)
            : kind == 1 ? new Color32(250, 170, 92, 255) : new Color32(168, 136, 220, 255);
        Center(Circle(root, color, size * 0.86f).rectTransform, 0, -size * 0.06f);
        var leaf = UiFactory.CreateImage(root, "Leaf", Leaf, size * 0.13f).rectTransform;
        leaf.sizeDelta = new Vector2(size * 0.42f, size * 0.26f);
        Center(leaf, size * 0.18f, size * 0.38f);
        leaf.localRotation = Quaternion.Euler(0, 0, 30);
        Center(Circle(root, new Color(1, 1, 1, 0.65f), size * 0.18f).rectTransform, -size * 0.18f, size * 0.08f);
        return root;
    }

    /// <summary>Home-screen artwork.</summary>
    public static void Draw(RectTransform parent)
    {
        const float size = 76f;
        var path = new[]
        {
            new Vector2(-150, -70), new Vector2(-95, -85), new Vector2(-40, -60), new Vector2(-10, -10),
            new Vector2(30, 35), new Vector2(85, 45),
        };
        for (int i = 0; i < path.Length; i++)
            Center(Circle(parent, BodyColor(i), size * (0.7f + i * 0.06f)).rectTransform, path[i].x, path[i].y);
        var head = Head(parent, size);
        Center(head, 130, 40);
        head.localRotation = Quaternion.Euler(0, 0, -20);
        Center(Snack(parent, 0, 70), 150, -80);
    }
}
