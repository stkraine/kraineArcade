using UnityEngine;
using UnityEngine.UI;

/// <summary>Colors and little pictures for Balloon Float: balloon, birds, stars, clouds, and the home-screen artwork.</summary>
public static class BalloonArt
{
    public static readonly Color Cloud = new Color32(255, 255, 255, 235);
    public static readonly Color Star = new Color32(250, 214, 96, 255);
    public static readonly Color BalloonPink = new Color32(249, 160, 180, 255);
    public static readonly Color Basket = new Color32(200, 150, 110, 255);
    public static readonly Color Bird = new Color32(184, 170, 236, 255);
    public static readonly Color Beak = new Color32(246, 176, 96, 255);

    // The sky goes from morning blue through lavender to a soft evening rose as you climb.
    private static readonly Color[] Sky =
    {
        new Color32(196, 230, 250, 255), new Color32(214, 208, 244, 255),
        new Color32(246, 206, 224, 255), new Color32(190, 196, 238, 255)
    };

    public static Color SkyAt(float height)
    {
        float t = Mathf.Clamp(height / 250f, 0f, 1f) * (Sky.Length - 1);
        int i = Mathf.Min(Sky.Length - 2, Mathf.FloorToInt(t));
        return Color.Lerp(Sky[i], Sky[i + 1], t - i);
    }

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

    /// <summary>A round balloon with a little basket and a smile, centred on its position.</summary>
    public static RectTransform MakeBalloon(Transform parent, float size)
    {
        var root = UiFactory.CreateRect(parent, "Balloon");
        Anchor(root);
        root.sizeDelta = new Vector2(size, size);
        var cord = UiFactory.CreateImage(root, "Cord", ArcadeTheme.Text, 3f);
        Center(cord.rectTransform, 0, -size * 0.55f, size * 0.04f, size * 0.3f);
        var basket = UiFactory.CreateImage(root, "Basket", Basket, size * 0.06f);
        Center(basket.rectTransform, 0, -size * 0.7f, size * 0.28f, size * 0.2f);
        var shadow = UiFactory.CreateImage(root, "Shadow", ArcadeTheme.Shadow, size * 0.5f);
        Center(shadow.rectTransform, 0, -size * 0.04f, size * 0.92f, size * 1.06f);
        var body = UiFactory.CreateImage(root, "Body", BalloonPink, size * 0.5f);
        Center(body.rectTransform, 0, size * 0.02f, size * 0.92f, size * 1.06f);
        var shine = UiFactory.CreateImage(body.transform, "Shine", new Color(1, 1, 1, 0.55f), size * 0.1f);
        Center(shine.rectTransform, -size * 0.24f, size * 0.26f, size * 0.14f, size * 0.24f);
        for (int side = -1; side <= 1; side += 2)
        {
            var eye = UiFactory.CreateImage(body.transform, "Eye", ArcadeTheme.Text, size * 0.05f);
            Center(eye.rectTransform, side * size * 0.17f, size * 0.02f, size * 0.1f, size * 0.12f);
        }
        var smile = UiFactory.CreateImage(body.transform, "Smile", ArcadeTheme.Text, size * 0.03f);
        Center(smile.rectTransform, 0, -size * 0.14f, size * 0.22f, size * 0.05f);
        return root;
    }

    /// <summary>A friendly round bird. It faces right; flip its x scale to face left.</summary>
    public static RectTransform MakeBird(Transform parent, float size)
    {
        var root = UiFactory.CreateRect(parent, "Bird");
        Anchor(root);
        root.sizeDelta = new Vector2(size, size);
        var shadow = UiFactory.CreateImage(root, "Shadow", ArcadeTheme.Shadow, size * 0.4f);
        Center(shadow.rectTransform, 0, -size * 0.06f, size * 0.9f, size * 0.7f);
        var body = UiFactory.CreateImage(root, "Body", Bird, size * 0.4f);
        Center(body.rectTransform, 0, 0, size * 0.9f, size * 0.7f);
        var wing = UiFactory.CreateImage(root, "Wing", new Color32(150, 134, 214, 255), size * 0.2f);
        wing.rectTransform.anchorMin = wing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        wing.rectTransform.pivot = new Vector2(0.5f, 0f);
        wing.rectTransform.anchoredPosition = new Vector2(-size * 0.1f, size * 0.1f);
        wing.rectTransform.sizeDelta = new Vector2(size * 0.34f, size * 0.44f);
        var beak = UiFactory.CreateImage(root, "Beak", Beak, size * 0.08f);
        Center(beak.rectTransform, size * 0.46f, -size * 0.02f, size * 0.2f, size * 0.14f);
        var eye = UiFactory.CreateImage(body.transform, "Eye", ArcadeTheme.Text, size * 0.05f);
        Center(eye.rectTransform, size * 0.22f, size * 0.1f, size * 0.1f, size * 0.1f);
        return root;
    }

    public static RectTransform MakeStar(Transform parent, float size)
    {
        var root = UiFactory.CreateRect(parent, "Star");
        Anchor(root);
        root.sizeDelta = new Vector2(size, size);
        // Two squares, one turned, make an eight-point star.
        for (int i = 0; i < 2; i++)
        {
            var point = UiFactory.CreateImage(root, "Point", Star, size * 0.12f);
            Center(point.rectTransform, 0, 0, size * 0.62f, size * 0.62f);
            point.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 45f);
        }
        return root;
    }

    public static RectTransform MakeCloud(Transform parent, float size)
    {
        var root = UiFactory.CreateRect(parent, "Cloud");
        Anchor(root);
        root.sizeDelta = new Vector2(size * 2f, size);
        var a = UiFactory.CreateImage(root, "Puff", Cloud, size * 0.5f);
        Center(a.rectTransform, -size * 0.5f, -size * 0.1f, size * 0.9f, size * 0.6f);
        var b = UiFactory.CreateImage(root, "Puff", Cloud, size * 0.5f);
        Center(b.rectTransform, 0, size * 0.1f, size * 1.1f, size * 0.8f);
        var c = UiFactory.CreateImage(root, "Puff", Cloud, size * 0.5f);
        Center(c.rectTransform, size * 0.55f, -size * 0.1f, size * 0.9f, size * 0.55f);
        return root;
    }

    public static void Draw(RectTransform area)
    {
        var sky = UiFactory.CreateImage(area, "Sky", SkyAt(40f), 32f);
        UiFactory.Place(sky.rectTransform, 40, 0, 320, 280);
        var cloud = MakeCloud(sky.transform, 60f);
        cloud.anchoredPosition = new Vector2(240, -230);
        var star = MakeStar(sky.transform, 56f);
        star.anchoredPosition = new Vector2(268, -80);
        var bird = MakeBird(sky.transform, 70f);
        bird.anchoredPosition = new Vector2(70, -90);
        var balloon = MakeBalloon(sky.transform, 110f);
        balloon.anchoredPosition = new Vector2(170, -125);
    }
}
