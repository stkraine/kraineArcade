using UnityEngine;
using UnityEngine.UI;

/// <summary>Colors for the carts, and the home-screen artwork.</summary>
public static class SplashArt
{
    public static readonly Color Floor = new Color32(214, 236, 248, 255);
    public static readonly Color FloorAlt = new Color32(204, 228, 244, 255);
    public static readonly Color Block = new Color32(178, 164, 208, 255);
    public static readonly Color Balloon = new Color32(120, 190, 240, 255);
    public static readonly Color Droplet = new Color32(150, 208, 246, 255);

    // Player, then the four kinds of opponent.
    private static readonly Color[] Carts =
    {
        new Color32(249, 184, 196, 255), new Color32(184, 170, 236, 255), new Color32(160, 218, 196, 255),
        new Color32(246, 210, 108, 255), new Color32(246, 168, 128, 255)
    };

    public static Color CartColor(int kind) => Carts[Mathf.Clamp(kind, 0, Carts.Length - 1)];

    /// <summary>Builds a toy cart of the given size, centred on its parent, with a turret that can turn.</summary>
    public static Cart MakeCart(Transform parent, int kind, float size)
    {
        var root = UiFactory.CreateRect(parent, "Cart");
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(size, size);

        var shadow = UiFactory.CreateImage(root, "Shadow", ArcadeTheme.Shadow, size * 0.3f);
        Center(shadow.rectTransform, 0, -size * 0.06f, size, size);
        var turret = UiFactory.CreateImage(root, "Turret", ArcadeTheme.Text, size * 0.1f);
        turret.rectTransform.anchorMin = turret.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        turret.rectTransform.pivot = new Vector2(0f, 0.5f);
        turret.rectTransform.anchoredPosition = Vector2.zero;
        turret.rectTransform.sizeDelta = new Vector2(size * 0.98f, size * 0.28f);
        var body = UiFactory.CreateImage(root, "Body", CartColor(kind), size * 0.3f);
        Center(body.rectTransform, 0, 0, size * 0.9f, size * 0.9f);
        // Two little eyes keep it friendly. Opponents with a dot also differ in more than color.
        for (int side = -1; side <= 1; side += 2)
        {
            var eye = UiFactory.CreateImage(body.transform, "Eye", ArcadeTheme.Well, size * 0.09f);
            Center(eye.rectTransform, side * size * 0.17f, -size * 0.1f, size * 0.18f, size * 0.18f);
            var pupil = UiFactory.CreateImage(eye.transform, "Pupil", ArcadeTheme.Text, size * 0.04f);
            Center(pupil.rectTransform, 0, 0, size * 0.08f, size * 0.08f);
        }
        var hub = UiFactory.CreateImage(root, "Hub", ArcadeTheme.Text, size * 0.1f);
        Center(hub.rectTransform, 0, 0, size * 0.2f, size * 0.2f);
        hub.transform.SetAsLastSibling();
        return new Cart { Root = root, Turret = turret.rectTransform, Body = body };
    }

    public class Cart
    {
        public RectTransform Root, Turret;
        public Image Body;
    }

    private static void Center(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    public static void Draw(RectTransform area)
    {
        var floor = UiFactory.CreateImage(area, "Floor", Floor, 32f);
        UiFactory.Place(floor.rectTransform, 40, 0, 320, 280);
        var block = UiFactory.CreateImage(floor.transform, "Block", Block, 12f);
        UiFactory.Place(block.rectTransform, 150, 100, 110, 36);
        var player = MakeCart(floor.transform, 0, 90);
        player.Root.anchoredPosition = new Vector2(100, -210);
        player.Turret.localRotation = Quaternion.Euler(0, 0, 38);
        var enemy = MakeCart(floor.transform, 1, 90);
        enemy.Root.anchoredPosition = new Vector2(250, -60);
        enemy.Turret.localRotation = Quaternion.Euler(0, 0, -140);
        var balloon = UiFactory.CreateImage(floor.transform, "Balloon", Balloon, 14f);
        UiFactory.Place(balloon.rectTransform, 160, 140, 26, 26);
    }
}
