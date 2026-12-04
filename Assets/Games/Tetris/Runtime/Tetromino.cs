using System;

/// <summary>
/// Tetromino definitions with SRS rotation states.
/// Cell coordinates are relative to the piece origin in its local bounding box.
/// </summary>
public class Tetromino
{
    public TetrominoType Type { get; private set; }
    public RotationState Rotation { get; set; }
    public GridPosition Position { get; set; }

    public Tetromino(TetrominoType type)
    {
        Type = type;
        Rotation = RotationState.North;
        Position = GetSpawnPosition(type);
    }

    public static GridPosition GetSpawnPosition(TetrominoType type)
    {
        // Guideline: spawn centered (rounded left) on the two rows just above the visible field.
        // Local cells start at y = 2, so an origin of 18 puts the lowest cells on row 20.
        return type == TetrominoType.O ? new GridPosition(4, 18) : new GridPosition(3, 18);
    }

    public GridPosition[] GetCells()
    {
        return GetCells(Type, Rotation, Position);
    }

    public static GridPosition[] GetCells(TetrominoType type, RotationState rotation, GridPosition origin)
    {
        GridPosition[] local = GetLocalCells(type, rotation);
        var cells = new GridPosition[4];
        for (int i = 0; i < 4; i++)
            cells[i] = origin + local[i];
        return cells;
    }

    /// <summary>
    /// Local cell offsets for each piece/rotation (SRS states).
    /// </summary>
    public static GridPosition[] GetLocalCells(TetrominoType type, RotationState rotation)
    {
        switch (type)
        {
            case TetrominoType.I: return IStates[(int)rotation];
            case TetrominoType.O: return OStates[(int)rotation];
            case TetrominoType.T: return TStates[(int)rotation];
            case TetrominoType.S: return SStates[(int)rotation];
            case TetrominoType.Z: return ZStates[(int)rotation];
            case TetrominoType.J: return JStates[(int)rotation];
            case TetrominoType.L: return LStates[(int)rotation];
            default: throw new ArgumentOutOfRangeException(nameof(type));
        }
    }

    public void RotateClockwise()
    {
        Rotation = (RotationState)(((int)Rotation + 1) % 4);
    }

    public void RotateCounterClockwise()
    {
        Rotation = (RotationState)(((int)Rotation + 3) % 4);
    }

    public Tetromino Clone()
    {
        return new Tetromino(Type) { Rotation = Rotation, Position = Position };
    }

    // SRS states, y up. I turns within a 4x4 box, O never moves, JLSTZ turn about local (1,2).
    private static readonly GridPosition[][] IStates = new[]
    {
        new[] { new GridPosition(0,2), new GridPosition(1,2), new GridPosition(2,2), new GridPosition(3,2) }, // N
        new[] { new GridPosition(2,0), new GridPosition(2,1), new GridPosition(2,2), new GridPosition(2,3) }, // E
        new[] { new GridPosition(0,1), new GridPosition(1,1), new GridPosition(2,1), new GridPosition(3,1) }, // S
        new[] { new GridPosition(1,0), new GridPosition(1,1), new GridPosition(1,2), new GridPosition(1,3) }, // W
    };

    private static readonly GridPosition[][] OStates = new[]
    {
        new[] { new GridPosition(0,2), new GridPosition(1,2), new GridPosition(0,3), new GridPosition(1,3) }, // N
        new[] { new GridPosition(0,2), new GridPosition(1,2), new GridPosition(0,3), new GridPosition(1,3) }, // E
        new[] { new GridPosition(0,2), new GridPosition(1,2), new GridPosition(0,3), new GridPosition(1,3) }, // S
        new[] { new GridPosition(0,2), new GridPosition(1,2), new GridPosition(0,3), new GridPosition(1,3) }, // W
    };

    private static readonly GridPosition[][] TStates = new[]
    {
        new[] { new GridPosition(1,3), new GridPosition(0,2), new GridPosition(1,2), new GridPosition(2,2) }, // N
        new[] { new GridPosition(2,2), new GridPosition(1,3), new GridPosition(1,2), new GridPosition(1,1) }, // E
        new[] { new GridPosition(1,1), new GridPosition(2,2), new GridPosition(1,2), new GridPosition(0,2) }, // S
        new[] { new GridPosition(0,2), new GridPosition(1,1), new GridPosition(1,2), new GridPosition(1,3) }, // W
    };

    private static readonly GridPosition[][] SStates = new[]
    {
        new[] { new GridPosition(1,3), new GridPosition(2,3), new GridPosition(0,2), new GridPosition(1,2) }, // N
        new[] { new GridPosition(2,2), new GridPosition(2,1), new GridPosition(1,3), new GridPosition(1,2) }, // E
        new[] { new GridPosition(1,1), new GridPosition(0,1), new GridPosition(2,2), new GridPosition(1,2) }, // S
        new[] { new GridPosition(0,2), new GridPosition(0,3), new GridPosition(1,1), new GridPosition(1,2) }, // W
    };

    private static readonly GridPosition[][] ZStates = new[]
    {
        new[] { new GridPosition(0,3), new GridPosition(1,3), new GridPosition(1,2), new GridPosition(2,2) }, // N
        new[] { new GridPosition(2,3), new GridPosition(2,2), new GridPosition(1,2), new GridPosition(1,1) }, // E
        new[] { new GridPosition(2,1), new GridPosition(1,1), new GridPosition(1,2), new GridPosition(0,2) }, // S
        new[] { new GridPosition(0,1), new GridPosition(0,2), new GridPosition(1,2), new GridPosition(1,3) }, // W
    };

    private static readonly GridPosition[][] JStates = new[]
    {
        new[] { new GridPosition(0,3), new GridPosition(0,2), new GridPosition(1,2), new GridPosition(2,2) }, // N
        new[] { new GridPosition(2,3), new GridPosition(1,3), new GridPosition(1,2), new GridPosition(1,1) }, // E
        new[] { new GridPosition(2,1), new GridPosition(2,2), new GridPosition(1,2), new GridPosition(0,2) }, // S
        new[] { new GridPosition(0,1), new GridPosition(1,1), new GridPosition(1,2), new GridPosition(1,3) }, // W
    };

    private static readonly GridPosition[][] LStates = new[]
    {
        new[] { new GridPosition(2,3), new GridPosition(0,2), new GridPosition(1,2), new GridPosition(2,2) }, // N
        new[] { new GridPosition(2,1), new GridPosition(1,3), new GridPosition(1,2), new GridPosition(1,1) }, // E
        new[] { new GridPosition(0,1), new GridPosition(2,2), new GridPosition(1,2), new GridPosition(0,2) }, // S
        new[] { new GridPosition(0,3), new GridPosition(1,1), new GridPosition(1,2), new GridPosition(1,3) }, // W
    };
}
