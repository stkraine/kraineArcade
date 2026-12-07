using UnityEngine;
using UnityEngine.UI;

/// <summary>Colors and little pictures for Pond Hop: the frog, cars, logs, and the home-screen artwork.</summary>
public static class PondArt
{
    public static readonly Color Grass = new Color32(200, 232, 190, 255);
    public static readonly Color GrassAlt = new Color32(188, 224, 178, 255);
    public static readonly Color Road = new Color32(178, 182, 204, 255);
    public static readonly Color RoadLine = new Color32(236, 238, 250, 255);
    public static readonly Color Water = new Color32(150, 208, 240, 255);
    public static readonly Color Ripple = new Color32(176, 222, 246, 255);
    public static readonly Color Log = new Color32(196, 150, 112, 255);
    public static readonly Color LogRing = new Color32(170, 124, 90, 255);
    public static readonly Color Frog = new Color32(112, 200, 120, 255);
    public static readonly Color Splash = new Color32(150, 208, 246, 255);

    private static readonly Color[] Cars =
    {
        new Color32(249, 184, 196, 255), new Color32(246, 210, 108, 255), new Color32(184, 170, 236, 255),
        new Color32(160, 218, 196, 255), new Color32(246, 168, 128, 255)
    };

    public static Color CarColor(int index) => Cars[Mathf.Abs(index) % Cars.Length];

    /// <summary>A little car or truck, left edge at the parent's left. Headlights show which way it drives.</summary>
    public static RectTransform MakeCar(Transform parent, float length, float cell, int color, bool toRight)
    {
        float w = length * cell - 8f, h = cell - 24f;
        var root = UiFactory.CreateRect(parent, "Car");
        Anchor(root);
        root.sizeDelta = new Vector2(length * cell, cell);
        var shadow = UiFactory.CreateImage(root, "Shadow", ArcadeTheme.Shadow, 24f);
        Center(shadow.rectTransform, 0, -6, w, h);
        var body = UiFactory.CreateImage(root, "Body", CarColor(color), 24f);
        Center(body.rectTransform, 0, 0, w, h);
        float dir = toRight ? 1f : -1f;
        var window = UiFactory.CreateImage(body.transform, "Window", ArcadeTheme.Well, 10f);
        Center(window.rectTransform, dir * w * 0.12f, 0, w * 0.34f, h * 0.62f);
        for (int side = -1; side <= 1; side += 2)
        {
            var light = UiFactory.CreateImage(body.transform, "Light", new Color32(255, 246, 190, 255), 8f);
            Center(light.rectTransform, dir * (w / 2f - 12f), side * h * 0.28f, 14f, 16f);
        }
        return root;
    }

    /// <summary>A floating log with a few rings.</summary>
    public static RectTransform MakeLog(Transform parent, float length, float cell)
    {
        var root = UiFactory.CreateRect(parent, "Log");
        Anchor(root);
        root.sizeDelta = new Vector2(length * cell, cell);
        var shadow = UiFactory.CreateImage(root, "Shadow", ArcadeTheme.Shadow, 30f);
        Center(shadow.rectTransform, 0, -6, length * cell - 6f, cell - 26f);
        var body = UiFactory.CreateImage(root, "Body", Log, 30f);
        Center(body.rectTransform, 0, 0, length * cell - 6f, cell - 26f);
        for (int i = 0; i < Mathf.RoundToInt(length) + 1; i++)
        {
            var ring = UiFactory.CreateImage(body.transform, "Ring", LogRing, 8f);
            Center(ring.rectTransform, (i - Mathf.RoundToInt(length) / 2f) * cell * 0.9f, 0, 14f, cell * 0.3f);
        }
        return root;
    }

    /// <summary>A round green frog with big eyes, centred on its position.</summary>
    public static RectTransform MakeFrog(Transform parent, float size)
    {
        var root = UiFactory.CreateRect(parent, "Frog");
        Anchor(root);
        root.sizeDelta = new Vector2(size, size);
        var shadow = UiFactory.CreateImage(root, "Shadow", ArcadeTheme.Shadow, size * 0.4f);
        Center(shadow.rectTransform, 0, -size * 0.06f, size * 0.9f, size * 0.8f);
        var body = UiFactory.CreateImage(root, "Body", Frog, size * 0.4f);
        Center(body.rectTransform, 0, 0, size * 0.9f, size * 0.8f);
        for (int side = -1; side <= 1; side += 2)
        {
            var eye = UiFactory.CreateImage(body.transform, "Eye", ArcadeTheme.Well, size * 0.12f);
            Center(eye.rectTransform, side * size * 0.24f, size * 0.26f, size * 0.26f, size * 0.26f);
            var pupil = UiFactory.CreateImage(eye.transform, "Pupil", ArcadeTheme.Text, size * 0.05f);
            Center(pupil.rectTransform, 0, size * 0.02f, size * 0.12f, size * 0.12f);
        }
        var smile = UiFactory.CreateImage(body.transform, "Smile", new Color32(80, 150, 90, 255), size * 0.04f);
        Center(smile.rectTransform, 0, -size * 0.12f, size * 0.36f, size * 0.07f);
        return root;
    }

    public static void Anchor(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    private static void Center(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    public static void Draw(RectTransform area)
    {
        var frame = UiFactory.CreateImage(area, "Pond", Water, 32f);
        UiFactory.Place(frame.rectTransform, 40, 0, 320, 280);
        var road = UiFactory.CreateImage(frame.transform, "Road", Road, 0f);
        UiFactory.Place(road.rectTransform, 0, 150, 320, 70);
        var grass = UiFactory.CreateImage(frame.transform, "Grass", Grass, 0f);
        UiFactory.Place(grass.rectTransform, 0, 220, 320, 60);
        var logA = MakeLog(frame.transform, 2.2f, 56f);
        logA.anchoredPosition = new Vector2(100, -40);
        var logB = MakeLog(frame.transform, 2.2f, 56f);
        logB.anchoredPosition = new Vector2(230, -100);
        var car = MakeCar(frame.transform, 1.6f, 56f, 1, true);
        car.anchoredPosition = new Vector2(80, -185);
        var frog = MakeFrog(frame.transform, 70f);
        frog.anchoredPosition = new Vector2(230, -100);
    }
}
