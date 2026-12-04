using System;
using System.Linq;

/// <summary>One puzzle in progress, with no Unity objects. Cells run left to right, top to bottom; 0 is empty.</summary>
public class SudokuBoard
{
    private readonly int[] _givens, _values;

    public SudokuLevel Level { get; }
    public int Size => Level.Size;
    public int CellCount => Size * Size;

    public SudokuBoard(SudokuLevel level, int[] givens)
    {
        if (givens.Length != level.Size * level.Size || givens.Any(v => v < 0 || v > level.Size))
            throw new ArgumentException("Not a " + level.Name + " puzzle.", nameof(givens));
        Level = level;
        _givens = (int[])givens.Clone();
        _values = (int[])givens.Clone();
    }

    public int Value(int cell) => _values[cell];
    public bool IsGiven(int cell) => _givens[cell] != 0;
    public int EmptyCount => _values.Count(v => v == 0);

    /// <summary>Writes a number, or 0 to erase. Starting numbers cannot be changed.</summary>
    public bool Set(int cell, int value)
    {
        if (IsGiven(cell) || value < 0 || value > Size || _values[cell] == value || IsSolved) return false;
        _values[cell] = value;
        return true;
    }

    /// <summary>True if the same number is also in this cell's row, column or box.</summary>
    public bool HasConflict(int cell) =>
        _values[cell] != 0 && Enumerable.Range(0, CellCount)
            .Any(other => _values[other] == _values[cell] && SharesUnit(Level, cell, other));

    public bool IsSolved => EmptyCount == 0 && !Enumerable.Range(0, CellCount).Any(HasConflict);

    /// <summary>True for two different cells in the same row, column or box.</summary>
    public static bool SharesUnit(SudokuLevel level, int a, int b)
    {
        if (a == b) return false;
        int rowA = a / level.Size, columnA = a % level.Size, rowB = b / level.Size, columnB = b % level.Size;
        return rowA == rowB || columnA == columnB ||
               (rowA / level.BoxRows == rowB / level.BoxRows && columnA / level.BoxColumns == columnB / level.BoxColumns);
    }

    public string Save() => string.Concat(_givens) + "|" + string.Concat(_values);

    /// <returns>The saved board, or null if the text is not a valid save for this level.</returns>
    public static SudokuBoard Load(SudokuLevel level, string text)
    {
        var parts = (text ?? "").Split('|');
        int cells = level.Size * level.Size;
        if (parts.Length != 2 || parts.Any(p => p.Length != cells || p.Any(c => c < '0' || c - '0' > level.Size)))
            return null;
        var board = new SudokuBoard(level, parts[0].Select(c => c - '0').ToArray());
        for (int i = 0; i < cells; i++)
            if (!board.IsGiven(i)) board._values[i] = parts[1][i] - '0';
        return board;
    }
}
