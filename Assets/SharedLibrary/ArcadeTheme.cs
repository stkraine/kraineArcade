using UnityEngine;

/// <summary>
/// The arcade's visual style: soft pastels on cream, rounded shapes and dark plum text.
/// Shared colors and sizes live here. A game's own colors (such as piece colors) go in
/// that game's palette class.
/// </summary>
public static class ArcadeTheme
{
    // Surfaces
    public static readonly Color Background = new Color32(255, 247, 232, 255); // cream
    public static readonly Color Panel = new Color32(247, 234, 213, 255);      // deeper cream
    public static readonly Color Well = new Color32(255, 252, 245, 255);       // play area and cards
    public static readonly Color Overlay = new Color32(255, 247, 232, 150);
    public static readonly Color Shadow = new Color32(74, 62, 86, 31);

    public static readonly Color Transparent = new Color(1f, 1f, 1f, 0f);

    // Text
    public static readonly Color Text = new Color32(74, 62, 86, 255);
    public static readonly Color TextMuted = new Color32(110, 95, 118, 255);

    // Button roles
    public static readonly Color Primary = new Color32(249, 184, 196, 255);   // pink
    public static readonly Color Secondary = new Color32(214, 200, 240, 255); // lavender
    public static readonly Color Control = new Color32(188, 226, 214, 255);   // mint
    public static readonly Color Highlight = new Color32(246, 210, 108, 255); // butter

    // Corner radii, in design units
    public const float Radius = 28f;
    public const float CardRadius = 56f;

    // Type sizes
    public const int TitleSize = 104;
    public const int HeadingSize = 84;
    public const int ScoreSize = 96;
    public const int ValueSize = 52;
    public const int ButtonSize = 44;
    public const int BodySize = 44;
    public const int LabelSize = 40;
}
