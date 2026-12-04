using UnityEngine;

/// <summary>
/// Pastel piece colors, tuned to stay apart for color-blind players (by simulation).
/// </summary>
public static class TetrisPalette
{
    public static Color PieceColor(TetrominoType type)
    {
        switch (type)
        {
            case TetrominoType.I: return new Color32(137, 207, 232, 255);
            case TetrominoType.O: return new Color32(246, 210, 108, 255);
            case TetrominoType.T: return new Color32(197, 160, 224, 255);
            case TetrominoType.S: return new Color32(172, 220, 150, 255);
            case TetrominoType.Z: return new Color32(232, 122, 132, 255);
            case TetrominoType.J: return new Color32(116, 140, 214, 255);
            default: return new Color32(248, 176, 128, 255);
        }
    }

    /// <summary>Edge color that separates a block from the cream well.</summary>
    public static Color Rim(TetrominoType type) => Color.Lerp(PieceColor(type), ArcadeTheme.Text, 0.3f);

    public static Color GhostRim(TetrominoType type) => Color.Lerp(PieceColor(type), ArcadeTheme.Text, 0.4f);
}
