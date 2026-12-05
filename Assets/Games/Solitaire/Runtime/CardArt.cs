using UnityEngine;
using UnityEngine.UI;

/// <summary>Card colors and the four suit shapes, drawn in code so no art files are needed.</summary>
public static class CardArt
{
    public static readonly Color Red = new Color32(204, 78, 110, 255);
    public static readonly Color Dark = ArcadeTheme.Text;
    public static readonly Color Face = new Color32(255, 253, 248, 255);
    public static readonly Color Edge = new Color32(200, 188, 206, 255);
    public static readonly Color Back = new Color32(190, 172, 228, 255);

    private static readonly string[] Ranks = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
    private static readonly Sprite[] Suits = new Sprite[4];

    public static string RankName(int card) => Ranks[Klondike.Rank(card) - 1];
    public static Color SuitColor(int card) => Klondike.IsRed(card) ? Red : Dark;

    /// <summary>A white shape for a suit: spades, hearts, diamonds, clubs.</summary>
    public static Sprite Suit(int suit)
    {
        if (Suits[suit] != null) return Suits[suit];
        const int size = 128, samples = 3;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int px = 0; px < size; px++)
            for (int py = 0; py < size; py++)
            {
                int inside = 0;
                for (int i = 0; i < samples * samples; i++)
                {
                    float x = (px + (i % samples + 0.5f) / samples) / size * 2f - 1f;
                    float y = (py + (i / samples + 0.5f) / samples) / size * 2f - 1f;
                    if (Inside(suit, x, y)) inside++;
                }
                texture.SetPixel(px, py, new Color(1f, 1f, 1f, (float)inside / (samples * samples)));
            }
        texture.Apply();
        return Suits[suit] = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // x and y run from -1 to 1, y upwards.
    private static bool Inside(int suit, float x, float y)
    {
        switch (suit)
        {
            case 0: return Heart(x, -y + 0.15f) || Stem(x, y);
            case 1: return Heart(x, y);
            case 2: return Mathf.Abs(x) / 0.72f + Mathf.Abs(y) / 0.95f <= 1f;
            default:
                return Circle(x, y - 0.45f, 0.42f) || Circle(x - 0.45f, y + 0.18f, 0.42f) ||
                       Circle(x + 0.45f, y + 0.18f, 0.42f) || Circle(x, y + 0.05f, 0.2f) || Stem(x, y);
        }
    }

    // Two round lobes over a point.
    private static bool Heart(float x, float y)
    {
        if (Circle(x - 0.42f, y - 0.32f, 0.5f) || Circle(x + 0.42f, y - 0.32f, 0.5f)) return true;
        return y <= 0.32f && y >= -0.88f && Mathf.Abs(x) <= 0.86f * (y + 0.88f) / 1.0f && Mathf.Abs(x) <= 0.9f;
    }

    private static bool Circle(float x, float y, float radius) => x * x + y * y <= radius * radius;

    private static bool Stem(float x, float y) => y < -0.2f && y > -0.95f && Mathf.Abs(x) <= 0.08f + (-0.2f - y) * 0.28f;

    public static Image Icon(Transform parent, int suit, Color color, float x, float y, float size)
    {
        var icon = UiFactory.CreateImage(parent, "Suit", color, 0f);
        icon.sprite = Suit(suit);
        UiFactory.Place(icon.rectTransform, x, y, size, size);
        return icon;
    }

    /// <summary>The home-screen artwork: a fan of three cards.</summary>
    public static void Draw(RectTransform area)
    {
        int[] cards = { 0, 25, 38 }; // ace of spades, queen of hearts, king of diamonds
        for (int i = 0; i < cards.Length; i++)
        {
            var edge = UiFactory.CreateImage(area, "Card", Edge, 28f);
            UiFactory.Place(edge.rectTransform, 40 + i * 90, 20 + i * 12, 170, 236);
            var face = UiFactory.CreateImage(edge.transform, "Face", Face, 24f);
            UiFactory.Place(face.rectTransform, 5, 5, 160, 226);
            var rank = UiFactory.CreateText(face.transform, RankName(cards[i]), 64, SuitColor(cards[i]));
            UiFactory.Place(rank.rectTransform, 6, 6, 80, 76);
            Icon(face.transform, Klondike.Suit(cards[i]), SuitColor(cards[i]), 35, 100, 90);
        }
    }
}
