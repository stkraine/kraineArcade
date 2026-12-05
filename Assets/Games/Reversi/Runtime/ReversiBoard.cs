using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The rules, on an 8x8 board. Cells are numbered 0-63 row by row. Players are 1 and 2; 0 is empty.
/// </summary>
public class ReversiBoard
{
    public const int Size = 8;
    public const int CellCount = Size * Size;

    private readonly int[] _cells = new int[CellCount];

    public int Current { get; private set; } = 1;
    public bool IsOver { get; private set; }
    /// <summary>True when the last move left the other player with nowhere to go.</summary>
    public bool Passed { get; private set; }

    public ReversiBoard()
    {
        _cells[27] = _cells[36] = 2;
        _cells[28] = _cells[35] = 1;
    }

    /// <summary>A given position; for tests.</summary>
    public ReversiBoard(int[] cells, int current)
    {
        cells.CopyTo(_cells, 0);
        Current = current;
        IsOver = !HasMove(1) && !HasMove(2);
        if (!IsOver && !HasMove(Current)) Current = 3 - Current;
    }

    public ReversiBoard Clone()
    {
        var copy = new ReversiBoard();
        _cells.CopyTo(copy._cells, 0);
        copy.Current = Current;
        copy.IsOver = IsOver;
        return copy;
    }

    public int Cell(int index) => _cells[index];
    public int Count(int player) => _cells.Count(c => c == player);
    /// <summary>The player with more discs once the game is over; 0 for a draw or unfinished game.</summary>
    public int Winner => !IsOver || Count(1) == Count(2) ? 0 : Count(1) > Count(2) ? 1 : 2;

    /// <summary>The discs that would turn over if the current player played here.</summary>
    public List<int> Flips(int index) => Flips(index, Current);

    private List<int> Flips(int index, int player)
    {
        var flips = new List<int>();
        if (_cells[index] != 0) return flips;
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                int x = index % Size + dx, y = index / Size + dy, run = 0;
                while (Inside(x, y) && _cells[y * Size + x] == 3 - player) { x += dx; y += dy; run++; }
                if (run == 0 || !Inside(x, y) || _cells[y * Size + x] != player) continue;
                for (int i = 1; i <= run; i++) flips.Add(index + i * (dy * Size + dx));
            }
        return flips;
    }

    private static bool Inside(int x, int y) => x >= 0 && x < Size && y >= 0 && y < Size;

    public bool CanPlay(int index) => !IsOver && Flips(index, Current).Count > 0;

    public IEnumerable<int> Moves() => Enumerable.Range(0, CellCount).Where(CanPlay);

    private bool HasMove(int player) => Enumerable.Range(0, CellCount).Any(i => Flips(i, player).Count > 0);

    public bool Play(int index)
    {
        if (IsOver) return false;
        var flips = Flips(index, Current);
        if (flips.Count == 0) return false;
        _cells[index] = Current;
        foreach (int flip in flips) _cells[flip] = Current;

        Passed = false;
        if (HasMove(3 - Current)) Current = 3 - Current;
        else if (HasMove(Current)) Passed = true;
        else IsOver = true;
        return true;
    }
}
