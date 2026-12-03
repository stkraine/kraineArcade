using System;
using System.Collections.Generic;

/// <summary>
/// Guideline-aligned Tetris game state machine (bringup): 7-bag, hold, SRS, lock delay,
/// ghost, line clears, scoring, levels, and basic T-spin/back-to-back/combo tracking.
/// </summary>
public class TetrisGame
{
    public TetrisBoard Board { get; private set; }
    public SevenBagRandomizer Randomizer { get; private set; }
    public Tetromino ActivePiece { get; private set; }
    public TetrominoType? HoldPiece { get; private set; }
    public bool HoldUsed { get; private set; }
    public bool IsGameOver { get; private set; }

    public int Score { get; private set; }
    public int Level { get; private set; }
    public int LinesClearedTotal { get; private set; }
    public int Combo { get; private set; }
    public bool BackToBackEligible { get; private set; }

    public float LockDelayTimer { get; private set; }
    public int LockResetCount { get; private set; }
    public bool LastActionWasRotation { get; private set; }
    public int LastKickIndex { get; private set; }

    public const int PreviewCount = 6;

    /// <summary>Raised after a piece locks and scoring is applied.</summary>
    public event Action<PieceLock> PieceLocked;

    private readonly int _startLevel;
    private bool _lockDelayStarted;
    private int _lowestRow;

    public TetrisGame(int? seed = null, int startLevel = 1)
    {
        Board = new TetrisBoard();
        Randomizer = new SevenBagRandomizer(seed);
        _startLevel = Math.Max(1, startLevel);
        Level = _startLevel;
        SpawnNext();
    }

    public IEnumerable<TetrominoType> GetPreview()
    {
        for (int i = 0; i < PreviewCount; i++)
            yield return Randomizer.Peek(i);
    }

    public bool SpawnNext()
    {
        HoldUsed = false;
        var type = Randomizer.Next();
        return EnterPiece(type);
    }

    private bool EnterPiece(TetrominoType type)
    {
        ActivePiece = new Tetromino(type);
        ResetPieceState();
        if (!Board.CanPlace(ActivePiece))
        {
            IsGameOver = true;
            return false;
        }
        // Guideline: a new piece immediately drops one row into view if nothing blocks it.
        var below = new GridPosition(ActivePiece.Position.X, ActivePiece.Position.Y - 1);
        if (Board.CanPlace(type, ActivePiece.Rotation, below))
        {
            ActivePiece.Position = below;
            _lowestRow = LowestRow();
        }
        return true;
    }

    private void ResetPieceState()
    {
        LockDelayTimer = 0f;
        LockResetCount = 0;
        LastActionWasRotation = false;
        LastKickIndex = 0;
        _lockDelayStarted = false;
        _lowestRow = LowestRow();
    }

    private int LowestRow()
    {
        int lowest = int.MaxValue;
        foreach (var cell in ActivePiece.GetCells())
            lowest = Math.Min(lowest, cell.Y);
        return lowest;
    }

    /// <summary>Replaces the falling piece; used to set up board scenarios.</summary>
    public void SetActivePiece(Tetromino piece)
    {
        ActivePiece = piece;
        ResetPieceState();
    }

    public bool Move(int dx, int dy)
    {
        if (IsGameOver || ActivePiece == null) return false;
        var moved = ActivePiece.Clone();
        moved.Position = new GridPosition(moved.Position.X + dx, moved.Position.Y + dy);
        if (!Board.CanPlace(moved)) return false;
        ActivePiece = moved;
        LastActionWasRotation = false;
        OnSuccessfulMoveOrRotate(dy == 0);
        return true;
    }

    public bool SoftDrop()
    {
        if (Move(0, -1))
        {
            Score += 1; // guideline: soft drop scoring varies; common to award 1 per cell
            return true;
        }
        return false;
    }

    public int HardDrop()
    {
        if (IsGameOver || ActivePiece == null) return 0;
        int cells = 0;
        while (Move(0, -1)) cells++;
        Score += cells * 2;
        LockActivePiece();
        return cells;
    }

    public bool Rotate(bool clockwise)
    {
        if (IsGameOver || ActivePiece == null) return false;
        if (ActivePiece.Type == TetrominoType.O)
        {
            LastActionWasRotation = true;
            LastKickIndex = 0;
            return true; // O rotates in place
        }

        var from = ActivePiece.Rotation;
        var to = (RotationState)(((int)from + (clockwise ? 1 : 3)) % 4);
        var kicks = SRSKickData.GetKicks(ActivePiece.Type, from, to);
        for (int i = 0; i < kicks.Length; i++)
        {
            var origin = ActivePiece.Position + kicks[i];
            if (Board.CanPlace(ActivePiece.Type, to, origin))
            {
                ActivePiece.Rotation = to;
                ActivePiece.Position = origin;
                LastActionWasRotation = true;
                LastKickIndex = i;
                OnSuccessfulMoveOrRotate(true);
                return true;
            }
        }
        return false;
    }

    public bool Hold()
    {
        if (IsGameOver || ActivePiece == null || HoldUsed) return false;
        var current = ActivePiece.Type;
        var next = HoldPiece ?? Randomizer.Next();
        HoldPiece = current;
        HoldUsed = true;
        return EnterPiece(next);
    }

    /// <summary>
    /// Advance lock delay timer (seconds). When grounded and timer exceeds delay with move-reset rules, locks.
    /// </summary>
    public void Tick(float deltaSeconds)
    {
        if (IsGameOver || ActivePiece == null) return;
        if (!IsGrounded()) return;
        _lockDelayStarted = true;
        LockDelayTimer += deltaSeconds;
        if (LockDelayTimer >= TetrisGuideline.LockDelaySeconds || LockResetCount >= TetrisGuideline.MaxLockResets)
            LockActivePiece();
    }

    public bool IsGrounded()
    {
        if (ActivePiece == null) return false;
        return !Board.CanPlace(ActivePiece.Type, ActivePiece.Rotation,
            new GridPosition(ActivePiece.Position.X, ActivePiece.Position.Y - 1));
    }

    private void OnSuccessfulMoveOrRotate(bool countsAsReset)
    {
        int lowest = LowestRow();
        if (lowest < _lowestRow)
        {
            // Reaching a new lowest row restores the full lock delay and reset allowance.
            _lowestRow = lowest;
            _lockDelayStarted = false;
            LockDelayTimer = 0f;
            LockResetCount = 0;
        }
        else if (countsAsReset && _lockDelayStarted && LockResetCount < TetrisGuideline.MaxLockResets)
        {
            LockDelayTimer = 0f;
            LockResetCount++;
        }
    }

    private void LockActivePiece()
    {
        if (IsGameOver || ActivePiece == null) return;
        bool tspin = DetectTSpin();
        bool mini = tspin && DetectTSpinMini();
        var info = new PieceLock { Cells = ActivePiece.GetCells(), Rows = Board.RowsCompletedBy(ActivePiece) };
        int scoreBefore = Score, levelBefore = Level;
        var result = Board.LockPiece(ActivePiece);
        if (result.LockedCompletelyAboveVisible || result.OverlapDetected)
        {
            IsGameOver = true;
            ActivePiece = null;
            return;
        }
        ApplyScoring(result.LinesCleared, tspin, mini);
        info.Points = Score - scoreBefore;
        info.LeveledUp = Level > levelBefore;
        PieceLocked?.Invoke(info);
        SpawnNext();
    }

    private bool DetectTSpin()
    {
        if (ActivePiece == null || ActivePiece.Type != TetrominoType.T) return false;
        if (!LastActionWasRotation) return false;
        var center = Board.GetTCenter(ActivePiece);
        return Board.CountOccupiedCorners(center) >= 3;
    }

    /// <summary>
    /// A T-spin is a mini unless both corners beside the pointing side are filled,
    /// or the rotation needed the last kick offset.
    /// </summary>
    private bool DetectTSpinMini()
    {
        if (LastKickIndex == 4) return false;
        var center = Board.GetTCenter(ActivePiece);
        int dx = 0, dy = 0;
        switch (ActivePiece.Rotation)
        {
            case RotationState.North: dy = 1; break;
            case RotationState.East: dx = 1; break;
            case RotationState.South: dy = -1; break;
            default: dx = -1; break;
        }
        // (dy, dx) is perpendicular to the pointing direction.
        bool bothFront = Board.IsOccupied(center.X + dx + dy, center.Y + dy + dx)
                         && Board.IsOccupied(center.X + dx - dy, center.Y + dy - dx);
        return !bothFront;
    }

    private void ApplyScoring(int lines, bool tspin, bool mini)
    {
        if (lines > 0)
        {
            Combo++;
        }
        else
        {
            Combo = 0;
            if (tspin) Score += (mini ? 100 : 400) * Level; // T-spin no line
            return;
        }

        bool difficult = lines == 4 || tspin;
        int baseScore = 0;
        if (tspin)
        {
            if (mini)
                baseScore = lines == 1 ? 200 : 400; // mini single/double (approx)
            else
                baseScore = lines == 1 ? 800 : (lines == 2 ? 1200 : 1600);
        }
        else
        {
            baseScore = lines == 1 ? 100 : (lines == 2 ? 300 : (lines == 3 ? 500 : 800));
        }

        int add = baseScore * Level;
        if (BackToBackEligible && difficult)
            add = (int)(add * 1.5f);
        if (Combo > 1)
            add += 50 * (Combo - 1) * Level;

        Score += add;
        LinesClearedTotal += lines;
        BackToBackEligible = difficult;
        Level = _startLevel + (LinesClearedTotal / 10);
    }

    public int GetFallIntervalMs()
    {
        // Approximate guideline/Worlds-like curve for bringup (ms per row)
        int lvl = Math.Min(Level, 15);
        int[] ms = { 1000, 793, 618, 473, 355, 262, 190, 135, 94, 66, 45, 35, 28, 22, 17 };
        return ms[lvl - 1];
    }
}

/// <summary>What happened when a piece locked; used for visual and audio feedback.</summary>
public class PieceLock
{
    public GridPosition[] Cells;
    /// <summary>Cleared row indices, bottom first, as they were before the stack collapsed.</summary>
    public List<int> Rows;
    public int Points;
    public bool LeveledUp;
}
