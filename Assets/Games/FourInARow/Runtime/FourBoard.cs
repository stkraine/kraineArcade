using System.Collections.Generic;

/// <summary>The rules, with no Unity objects. Row 0 is the bottom; players are 1 and 2.</summary>
public class FourBoard
{
    public const int Columns = 7;
    public const int Rows = 6;

    private static readonly int[][] Directions = { new[] { 1, 0 }, new[] { 0, 1 }, new[] { 1, 1 }, new[] { 1, -1 } };

    private readonly int[,] _cells = new int[Columns, Rows];
    private readonly int[] _heights = new int[Columns];
    private readonly Stack<int> _moves = new Stack<int>();
    private readonly List<(int column, int row)> _line = new List<(int, int)>();

    public int Current { get; private set; } = 1;
    /// <summary>0 while playing or after a draw.</summary>
    public int Winner { get; private set; }
    public int MoveCount => _moves.Count;
    public bool IsOver => Winner != 0 || MoveCount == Columns * Rows;
    /// <summary>The discs that won, or empty.</summary>
    public IReadOnlyList<(int column, int row)> WinningLine => _line;

    public int Cell(int column, int row) => _cells[column, row];
    public bool CanDrop(int column) => !IsOver && column >= 0 && column < Columns && _heights[column] < Rows;

    /// <summary>Drops the current player's disc and passes the turn.</summary>
    public bool Drop(int column)
    {
        if (!CanDrop(column)) return false;
        int row = _heights[column]++;
        _cells[column, row] = Current;
        _moves.Push(column);
        FindLine(column, row);
        Current = 3 - Current;
        return true;
    }

    /// <summary>Takes back the last disc.</summary>
    public void Undo()
    {
        int column = _moves.Pop();
        _cells[column, --_heights[column]] = 0;
        Current = 3 - Current;
        Winner = 0;
        _line.Clear();
    }

    private void FindLine(int column, int row)
    {
        int player = _cells[column, row];
        foreach (var d in Directions)
        {
            int back = Run(column, row, -d[0], -d[1], player);
            int length = back + 1 + Run(column, row, d[0], d[1], player);
            if (length < 4) continue;
            Winner = player;
            for (int i = 0; i < length; i++)
                _line.Add((column + (i - back) * d[0], row + (i - back) * d[1]));
            return;
        }
    }

    private int Run(int column, int row, int dx, int dy, int player)
    {
        int count = 0;
        for (int x = column + dx, y = row + dy;
             x >= 0 && x < Columns && y >= 0 && y < Rows && _cells[x, y] == player;
             x += dx, y += dy)
            count++;
        return count;
    }
}
