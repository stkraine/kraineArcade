using System.Collections.Generic;
using System.Linq;

/// <summary>One step: a slide, or a jump over a captured piece.</summary>
public struct CheckersStep
{
    public int From, To;
    /// <summary>The cell of the piece jumped over, or -1 for a slide.</summary>
    public int Captured;
    public bool IsJump => Captured >= 0;
}

/// <summary>
/// The rules of checkers (English draughts) on an 8x8 board. Cells are numbered 0-63 row by row from
/// the top left; only the dark squares, where x + y is odd, are used. Player 1 starts at the bottom and
/// moves up; player 2 starts at the top. A cell holds 0, 1 or 2 for a player's man, 3 or 4 for a king.
/// </summary>
public class CheckersBoard
{
    public const int Size = 8;
    public const int CellCount = Size * Size;
    private const int QuietLimit = 80; // moves of kings without a jump before a draw

    private readonly int[] _cells = new int[CellCount];

    public int Current { get; private set; } = 1;
    /// <summary>The piece in the middle of a run of jumps, which must jump again; -1 otherwise.</summary>
    public int ChainFrom { get; private set; } = -1;
    public bool IsOver { get; private set; }
    /// <summary>The winner; 0 for a draw or an unfinished game.</summary>
    public int Winner { get; private set; }
    private int _quiet;

    public CheckersBoard()
    {
        for (int i = 0; i < CellCount; i++)
        {
            if (!IsDark(i)) continue;
            if (i / Size < 3) _cells[i] = 2;
            else if (i / Size > 4) _cells[i] = 1;
        }
    }

    /// <summary>A given position, for tests.</summary>
    public CheckersBoard(int[] cells, int current)
    {
        cells.CopyTo(_cells, 0);
        Current = current;
        CheckEnd(3 - current);
    }

    public CheckersBoard Clone()
    {
        var copy = new CheckersBoard();
        _cells.CopyTo(copy._cells, 0);
        copy.Current = Current;
        copy.ChainFrom = ChainFrom;
        copy.IsOver = IsOver;
        copy.Winner = Winner;
        copy._quiet = _quiet;
        return copy;
    }

    public static bool IsDark(int cell) => (cell % Size + cell / Size) % 2 == 1;
    public int Cell(int index) => _cells[index];
    public static int Owner(int piece) => piece == 0 ? 0 : (piece - 1) % 2 + 1;
    public static bool IsKing(int piece) => piece > 2;
    public int Count(int player) => _cells.Count(c => Owner(c) == player);

    /// <summary>The legal steps for the current player. Jumps are compulsory.</summary>
    public List<CheckersStep> Steps()
    {
        var steps = new List<CheckersStep>();
        if (IsOver) return steps;
        if (ChainFrom >= 0)
        {
            AddJumps(ChainFrom, steps);
            return steps;
        }
        for (int i = 0; i < CellCount; i++)
            if (Owner(_cells[i]) == Current) AddJumps(i, steps);
        if (steps.Count > 0) return steps;
        for (int i = 0; i < CellCount; i++)
            if (Owner(_cells[i]) == Current) AddSlides(i, steps);
        return steps;
    }

    // Men go forward only; kings both ways.
    private IEnumerable<(int dx, int dy)> Directions(int piece)
    {
        int forward = Owner(piece) == 1 ? -1 : 1;
        yield return (-1, forward);
        yield return (1, forward);
        if (!IsKing(piece)) yield break;
        yield return (-1, -forward);
        yield return (1, -forward);
    }

    private static bool Inside(int x, int y) => x >= 0 && x < Size && y >= 0 && y < Size;

    private void AddSlides(int from, List<CheckersStep> steps)
    {
        foreach (var (dx, dy) in Directions(_cells[from]))
        {
            int x = from % Size + dx, y = from / Size + dy;
            if (Inside(x, y) && _cells[y * Size + x] == 0)
                steps.Add(new CheckersStep { From = from, To = y * Size + x, Captured = -1 });
        }
    }

    private void AddJumps(int from, List<CheckersStep> steps)
    {
        int owner = Owner(_cells[from]);
        foreach (var (dx, dy) in Directions(_cells[from]))
        {
            int mx = from % Size + dx, my = from / Size + dy, lx = mx + dx, ly = my + dy;
            if (!Inside(lx, ly)) continue;
            int over = _cells[my * Size + mx];
            if (Owner(over) == 3 - owner && _cells[ly * Size + lx] == 0)
                steps.Add(new CheckersStep { From = from, To = ly * Size + lx, Captured = my * Size + mx });
        }
    }

    public bool Play(int from, int to)
    {
        foreach (var step in Steps())
            if (step.From == from && step.To == to) return Play(step);
        return false;
    }

    public bool Play(CheckersStep step)
    {
        int piece = _cells[step.From];
        bool man = !IsKing(piece);
        _cells[step.From] = 0;
        _cells[step.To] = piece;
        if (step.IsJump) _cells[step.Captured] = 0;

        bool crowned = man && (step.To / Size == (Current == 1 ? 0 : Size - 1));
        if (crowned) _cells[step.To] = piece + 2;
        _quiet = step.IsJump || man ? 0 : _quiet + 1;

        // A piece that can jump again must, unless it was just crowned.
        var more = new List<CheckersStep>();
        if (step.IsJump && !crowned) AddJumps(step.To, more);
        if (more.Count > 0)
        {
            ChainFrom = step.To;
            return true;
        }

        ChainFrom = -1;
        int mover = Current;
        Current = 3 - Current;
        CheckEnd(mover);
        return true;
    }

    // The player to move loses if they cannot move; a long run of quiet moves is a draw.
    private void CheckEnd(int lastMover)
    {
        if (Steps().Count == 0)
        {
            IsOver = true;
            Winner = lastMover;
        }
        else if (_quiet >= QuietLimit)
        {
            IsOver = true;
            Winner = 0;
        }
    }
}
