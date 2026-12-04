using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>White, anti-aliased sprites generated at runtime, tinted by the Image that uses them.</summary>
public static class UiSprites
{
    public const int CornerPixels = 64;

    private const int IconPixels = 128;
    private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    /// <summary>Nine-sliced filled rounded rectangle.</summary>
    public static Sprite Rounded() => Corner("fill", 0f);

    /// <summary>Nine-sliced rounded outline. Thickness is relative to the corner radius.</summary>
    public static Sprite Ring(float thicknessOverRadius) =>
        Corner("ring" + thicknessOverRadius, thicknessOverRadius * CornerPixels);

    public static Sprite ArrowLeft() => Icon("left", p => Chevron(new Vector2(-p.x, p.y)));
    public static Sprite ArrowRight() => Icon("right", p => Chevron(p));
    public static Sprite ArrowDown() => Icon("down", p => Chevron(new Vector2(-p.y, p.x)));
    public static Sprite RotateClockwise() => Icon("cw", p => CurvedArrow(p));
    public static Sprite RotateCounterClockwise() => Icon("ccw", p => CurvedArrow(new Vector2(-p.x, p.y)));

    public static Sprite ArrowUp() => Icon("up", p => Chevron(new Vector2(p.y, p.x)));

    private static Sprite Corner(string key, float ring)
    {
        if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
        const int size = CornerPixels * 2 + 2;
        var sprite = Draw(size, (x, y) =>
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x - size / 2f) - 1f);
            float dy = Mathf.Max(0f, Mathf.Abs(y - size / 2f) - 1f);
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            float outer = Mathf.Clamp01(CornerPixels - distance + 0.5f);
            if (ring <= 0f) return outer;
            return outer * Mathf.Clamp01(distance - (CornerPixels - ring) + 0.5f);
        }, Vector4.one * CornerPixels);
        return Cache[key] = sprite;
    }

    /// <summary>Rasterizes a shape defined on the square -1..1, with 4x4 supersampling.</summary>
    private static Sprite Icon(string key, Func<Vector2, bool> inside)
    {
        if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
        var sprite = Draw(IconPixels, (x, y) =>
        {
            int hits = 0;
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                {
                    float px = x - 0.5f + (i + 0.5f) / 4f;
                    float py = y - 0.5f + (j + 0.5f) / 4f;
                    if (inside(new Vector2(px, py) / (IconPixels / 2f) - Vector2.one)) hits++;
                }
            return hits / 16f;
        }, Vector4.zero);
        return Cache[key] = sprite;
    }

    // A heavy chevron pointing right.
    private static bool Chevron(Vector2 p)
    {
        float y = Mathf.Abs(p.y);
        float tip = 0.55f - y;
        return y <= 0.75f && p.x <= tip && p.x >= tip - 0.55f;
    }

    // Three quarters of a circle with a head, turning clockwise.
    private static bool CurvedArrow(Vector2 p)
    {
        float radius = p.magnitude;
        float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
        bool arc = radius > 0.46f && radius < 0.72f && !(angle > 0f && angle < 90f);
        // Head at the top, pointing right.
        bool head = p.x >= 0f && p.x <= 0.5f && Mathf.Abs(p.y - 0.59f) <= (0.5f - p.x) * 0.75f;
        return arc || head;
    }

    private static Sprite Draw(int size, Func<float, float, float> alpha, Vector4 border)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha(x + 0.5f, y + 0.5f) * 255f));
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, border);
    }
}
