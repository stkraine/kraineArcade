using UnityEngine;

/// <summary>Home-screen artwork: a T piece and an S piece.</summary>
public static class TetrisArt
{
    private const float Size = 76f;

    public static void Draw(RectTransform parent)
    {
        Piece(parent, TetrominoType.T, 0, 20);
        Piece(parent, TetrominoType.S, 160, 112);
    }

    private static void Piece(Transform parent, TetrominoType type, float x, float y)
    {
        foreach (var cell in Tetromino.GetLocalCells(type, RotationState.North))
            new TetrisBlock(parent, x + cell.X * Size, y + (3 - cell.Y) * Size, Size - 5, 16f).ShowPiece(type, false);
    }
}
