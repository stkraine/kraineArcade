using UnityEngine;
using UnityEngine.UI;

/// <summary>Colors and little pictures for Marble Maze: the board, marble, holes, goal, and the home-screen artwork.</summary>
public static class MarbleArt
{
    public static readonly Color Floor = new Color32(250, 238, 214, 255);
    public static readonly Color FloorAlt = new Color32(244, 228, 200, 255);
    public static readonly Color Wall = new Color32(178, 164, 208, 255);
    public static readonly Color Hole = new Color32(90, 80, 112, 255);
    public static readonly Color HoleRim = new Color32(206, 190, 170, 255);
    public static readonly Color Goal = new Color32(160, 218, 196, 255);
    public static readonly Color Ball = new Color32(255, 250, 244, 255);
    public static readonly Color Dot = new Color32(249, 160, 180, 255);

    private static void Center(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    public static void Anchor(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    /// <summary>A pearly marble with a pink dot and a shine, centred on its position. The dot turns as it rolls.</summary>
    public static RectTransform MakeMarble(Transform parent, float size, out RectTransform spin)
    {
        var root = UiFactory.CreateRect(parent, "Marble");
        Anchor(root);
        root.sizeDelta = new Vector2(size, size);
        var shadow = UiFactory.CreateImage(root, "Shadow", ArcadeTheme.Shadow, size * 0.5f);
        Center(shadow.rectTransform, size * 0.04f, -size * 0.1f, size, size);
        var body = UiFactory.CreateImage(root, "Body", Ball, size * 0.5f);
        Center(body.rectTransform, 0, 0, size, size);
        spin = UiFactory.CreateRect(body.transform, "Spin");
        Center(spin, 0, 0, size, size);
        var dot = UiFactory.CreateImage(spin, "Dot", Dot, size * 0.1f);
        Center(dot.rectTransform, size * 0.2f, -size * 0.08f, size * 0.22f, size * 0.22f);
        var dot2 = UiFactory.CreateImage(spin, "Dot", new Color32(160, 218, 196, 255), size * 0.08f);
        Center(dot2.rectTransform, -size * 0.2f, size * 0.12f, size * 0.18f, size * 0.18f);
        var shine = UiFactory.CreateImage(body.transform, "Shine", new Color(1, 1, 1, 0.9f), size * 0.1f);
        Center(shine.rectTransform, -size * 0.2f, size * 0.22f, size * 0.22f, size * 0.14f);
        return root;
    }

    public static void Draw(RectTransform area)
    {
        var board = UiFactory.CreateImage(area, "Board", Floor, 32f);
        UiFactory.Place(board.rectTransform, 40, 0, 320, 280);
        var wallA = UiFactory.CreateImage(board.transform, "Wall", Wall, 12f);
        UiFactory.Place(wallA.rectTransform, 0, 90, 220, 36);
        var wallB = UiFactory.CreateImage(board.transform, "Wall", Wall, 12f);
        UiFactory.Place(wallB.rectTransform, 100, 190, 220, 36);
        var hole = UiFactory.CreateImage(board.transform, "Hole", HoleRim, 100f);
        UiFactory.Place(hole.rectTransform, 238, 118, 64, 64);
        var inner = UiFactory.CreateImage(hole.transform, "Inner", Hole, 100f);
        UiFactory.Place(inner.rectTransform, 8, 8, 48, 48);
        var goal = UiFactory.CreateImage(board.transform, "Goal", Goal, 100f);
        UiFactory.Place(goal.rectTransform, 40, 224, 64, 64 - 12);
        MakeMarble(board.transform, 64f, out _).anchoredPosition = new Vector2(50, -52);
    }
}
