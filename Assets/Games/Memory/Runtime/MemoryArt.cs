using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// The card pictures, drawn in code so there is nothing to license. Shapes use a 100x100 canvas with
/// y pointing down, and a small subset of SVG path syntax (absolute M, L, C, Q and Z).
/// </summary>
public static class MemoryArt
{
    private const int Pixels = 200;
    private const int SubRows = 4;

    private static readonly Dictionary<int, Sprite> Cache = new Dictionary<int, Sprite>();

    private class Layer
    {
        public List<Vector2> Points;
        public Color Color;
    }

    private static readonly Color Leaf = Rgb(0x9fd0a8), Stem = Rgb(0x8a6b52), Cream = Rgb(0xfff3d6),
        Pink = Rgb(0xf9b8c4), Rose = Rgb(0xf28b9b), Berry = Rgb(0xe8697d), Mint = Rgb(0xbce2d6),
        Lavender = Rgb(0xd6c8f0), Butter = Rgb(0xf6d86c), Peach = Rgb(0xf9bf78), Dough = Rgb(0xeac394),
        Grape = Rgb(0xb49bdc), Green = Rgb(0xa8d88f), Plum = Rgb(0x4a3e56);

    /// <summary>A white star for the back of a card, tinted by its Image.</summary>
    public static Sprite Star() => Cached(-1, () => new List<Layer>
    {
        Path("M50 6 L62 37 L95 39 L70 60 L78 93 L50 75 L22 93 L30 60 L5 39 L38 37 Z", Color.white)
    });

    /// <summary>One of <see cref="MemoryGame.PictureCount"/> fruits and treats.</summary>
    public static Sprite Picture(int index) => Cached(index, () => Layers(index));

    private static List<Layer> Layers(int index)
    {
        var l = new List<Layer>();
        switch (index)
        {
            case 0: // strawberry
                l.Add(Path("M50 90 C25 75 12 52 20 36 C28 22 42 26 50 32 C58 26 72 22 80 36 C88 52 75 75 50 90 Z", Rose));
                l.Add(Ellipse(40, 28, 13, 7, Leaf, 25));
                l.Add(Ellipse(60, 28, 13, 7, Leaf, -25));
                foreach (var seed in new[] { V(35, 48), V(50, 56), V(65, 48), V(42, 68), V(58, 70) })
                    l.Add(Circle(seed.x, seed.y, 2.8f, Cream));
                break;
            case 1: // apple
                l.Add(Path("M50 34 C70 18 90 36 84 60 C78 86 62 90 50 82 C38 90 22 86 16 60 C10 36 30 18 50 34 Z", Green));
                l.Add(Line(50, 34, 54, 12, 5, Stem));
                l.Add(Ellipse(67, 18, 13, 7, Leaf, -30));
                break;
            case 2: // orange
                l.Add(Circle(50, 56, 34, Peach));
                l.Add(Circle(38, 45, 7, Cream));
                l.Add(Ellipse(60, 20, 13, 7, Leaf, -30));
                break;
            case 3: // cupcake
                l.Add(Path("M24 54 L76 54 L68 88 L32 88 Z", Mint));
                l.Add(Path("M20 56 C14 40 32 32 38 36 C40 18 64 18 64 36 C76 32 88 46 80 56 Z", Pink));
                l.Add(Circle(51, 20, 8, Berry));
                break;
            case 4: // donut
                l.Add(Circle(50, 52, 36, Dough));
                l.Add(Circle(50, 49, 31, Lavender));
                l.Add(Circle(50, 51, 12, Cream));
                l.Add(Line(30, 35, 37, 39, 4, Color.white));
                l.Add(Line(63, 30, 70, 25, 4, Rose));
                l.Add(Line(70, 55, 73, 62, 4, Color.white));
                l.Add(Line(28, 62, 35, 59, 4, Butter));
                l.Add(Line(51, 72, 59, 73, 4, Color.white));
                break;
            case 5: // lemon
                l.Add(Path("M12 56 Q22 24 50 28 Q78 24 88 56 Q78 86 50 82 Q22 86 12 56 Z", Butter));
                l.Add(Ellipse(52, 24, 13, 7, Leaf, -10));
                break;
            case 6: // cherries
                l.Add(Line(32, 62, 56, 16, 4, Stem));
                l.Add(Line(68, 68, 56, 16, 4, Stem));
                l.Add(Ellipse(69, 20, 14, 8, Leaf, 20));
                l.Add(Circle(31, 68, 18, Berry));
                l.Add(Circle(69, 72, 18, Berry));
                l.Add(Circle(25, 62, 4, Pink));
                l.Add(Circle(63, 66, 4, Pink));
                break;
            case 7: // grapes
                l.Add(Line(50, 28, 52, 10, 5, Stem));
                l.Add(Ellipse(66, 18, 14, 8, Leaf, -25));
                foreach (var grape in new[]
                    { V(30, 38), V(50, 36), V(70, 38), V(40, 55), V(60, 55), V(50, 72), V(50, 86) })
                {
                    l.Add(Circle(grape.x, grape.y, 11.5f, Grape));
                    l.Add(Circle(grape.x - 3.5f, grape.y - 3.5f, 2.5f, Lavender));
                }
                break;
            case 8: // watermelon slice
                l.Add(Path("M8 34 L92 34 C92 62 74 84 50 84 C26 84 8 62 8 34 Z", Leaf));
                l.Add(Path("M15 34 L85 34 C85 58 70 76 50 76 C30 76 15 58 15 34 Z", Cream));
                l.Add(Path("M20 34 L80 34 C80 54 67 70 50 70 C33 70 20 54 20 34 Z", Rose));
                foreach (var seed in new[] { V(36, 44), V(50, 55), V(64, 44) })
                    l.Add(Ellipse(seed.x, seed.y, 2.5f, 4f, Plum, 0));
                break;
            case 9: // ice cream
                l.Add(Path("M30 50 L70 50 L50 94 Z", Dough));
                l.Add(Circle(50, 44, 23, Mint));
                l.Add(Circle(50, 24, 17, Pink));
                l.Add(Circle(54, 9, 6, Berry));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(index));
        }
        return l;
    }

    private static Vector2 V(float x, float y) => new Vector2(x, y);

    private static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

    private static Layer Circle(float x, float y, float radius, Color color) => Ellipse(x, y, radius, radius, color, 0);

    private static Layer Ellipse(float x, float y, float rx, float ry, Color color, float degrees)
    {
        var points = new List<Vector2>();
        var turn = Quaternion.Euler(0, 0, degrees);
        for (int i = 0; i < 48; i++)
        {
            float a = i * Mathf.PI * 2f / 48f;
            points.Add(V(x, y) + (Vector2)(turn * new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry)));
        }
        return new Layer { Points = points, Color = color };
    }

    private static Layer Line(float x1, float y1, float x2, float y2, float width, Color color)
    {
        var side = V(y1 - y2, x2 - x1).normalized * (width / 2f);
        return new Layer
        {
            Points = new List<Vector2> { V(x1, y1) + side, V(x2, y2) + side, V(x2, y2) - side, V(x1, y1) - side },
            Color = color
        };
    }

    private static Layer Path(string data, Color color)
    {
        var tokens = data.Split(' ');
        var points = new List<Vector2>();
        int i = 0;
        float Number(string text) => float.Parse(text.TrimStart('M', 'L', 'C', 'Q'), CultureInfo.InvariantCulture);
        Vector2 Point()
        {
            var point = V(Number(tokens[i]), Number(tokens[i + 1]));
            i += 2;
            return point;
        }

        while (i < tokens.Length)
        {
            char command = tokens[i][0];
            if (command == 'Z') break;
            if (command == 'M' || command == 'L')
            {
                points.Add(Point());
                continue;
            }

            var start = points[points.Count - 1];
            var a = Point();
            var b = Point();
            var end = command == 'C' ? Point() : b;
            for (int step = 1; step <= 20; step++)
            {
                float t = step / 20f, u = 1f - t;
                points.Add(command == 'C'
                    ? u * u * u * start + 3 * u * u * t * a + 3 * u * t * t * b + t * t * t * end
                    : u * u * start + 2 * u * t * a + t * t * end);
            }
        }
        return new Layer { Points = points, Color = color };
    }

    private static Sprite Cached(int key, Func<List<Layer>> layers)
    {
        if (Cache.TryGetValue(key, out var sprite) && sprite != null) return sprite;

        var pixels = new Color[Pixels * Pixels];
        var coverage = new float[Pixels];
        var crossings = new List<float>();
        foreach (var layer in layers())
            for (int row = 0; row < Pixels; row++)
            {
                Array.Clear(coverage, 0, Pixels);
                for (int sub = 0; sub < SubRows; sub++)
                    Scan(layer.Points, (row + (sub + 0.5f) / SubRows) * 100f / Pixels, crossings, coverage);

                // Texture rows run bottom to top.
                int offset = (Pixels - 1 - row) * Pixels;
                for (int x = 0; x < Pixels; x++)
                {
                    float alpha = Mathf.Min(1f, coverage[x]);
                    if (alpha <= 0f) continue;
                    var under = pixels[offset + x];
                    float total = alpha + under.a * (1f - alpha);
                    var mixed = (layer.Color * alpha + under * (under.a * (1f - alpha))) / total;
                    mixed.a = total;
                    pixels[offset + x] = mixed;
                }
            }

        var texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels(pixels);
        texture.Apply();
        return Cache[key] = Sprite.Create(texture, new Rect(0, 0, Pixels, Pixels), new Vector2(0.5f, 0.5f));
    }

    // Adds one sub-row's share of each pixel that lies inside the polygon.
    private static void Scan(List<Vector2> points, float y, List<float> crossings, float[] coverage)
    {
        crossings.Clear();
        for (int i = 0, j = points.Count - 1; i < points.Count; j = i++)
        {
            Vector2 a = points[j], b = points[i];
            if ((a.y > y) != (b.y > y))
                crossings.Add((a.x + (y - a.y) / (b.y - a.y) * (b.x - a.x)) * Pixels / 100f);
        }
        crossings.Sort();
        for (int i = 0; i + 1 < crossings.Count; i += 2)
        {
            float from = Mathf.Clamp(crossings[i], 0, Pixels), to = Mathf.Clamp(crossings[i + 1], 0, Pixels);
            for (int x = (int)from; x < to; x++)
                coverage[x] += (Mathf.Min(to, x + 1) - Mathf.Max(from, x)) / SubRows;
        }
    }

    /// <summary>Home-screen artwork: two of the pictures.</summary>
    public static void DrawCardArt(RectTransform parent)
    {
        CardPicture(parent, 0, 5);
        CardPicture(parent, 3, 205);
    }

    private static void CardPicture(RectTransform parent, int index, float x)
    {
        var icon = UiFactory.CreateIcon(parent, Picture(index), 190f);
        icon.color = Color.white;
        UiFactory.Place(icon.rectTransform, x, 45, 190, 190);
    }
}
