using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>A field with hidden flowers, with no Unity objects. Cells run left to right, top to bottom.</summary>
public class FlowerField
{
    private readonly bool[] _flower, _open, _marked;
    private readonly Random _random;
    private bool _planted;

    public int Columns { get; }
    public int Rows { get; }
    public int Flowers { get; }
    public int CellCount => Columns * Rows;
    /// <summary>The flower that was stepped on, or -1.</summary>
    public int Trodden { get; private set; } = -1;

    public FlowerField(int columns, int rows, int flowers, int? seed = null)
    {
        // The first dig and its neighbors are always clear, so there must be room elsewhere.
        if (flowers < 1 || flowers > columns * rows - 9) throw new ArgumentOutOfRangeException(nameof(flowers));
        Columns = columns;
        Rows = rows;
        Flowers = flowers;
        _flower = new bool[CellCount];
        _open = new bool[CellCount];
        _marked = new bool[CellCount];
        _random = seed.HasValue ? new Random(seed.Value) : new Random();
    }

    public bool HasFlower(int cell) => _flower[cell];
    public bool IsOpen(int cell) => _open[cell];
    public bool IsMarked(int cell) => _marked[cell];
    public int MarkCount => _marked.Count(m => m);
    public bool IsLost => Trodden >= 0;
    public bool IsWon => !IsLost && _open.Count(o => o) == CellCount - Flowers;
    public bool IsOver => IsLost || IsWon;

    /// <summary>How many of the surrounding squares hide a flower.</summary>
    public int Nearby(int cell) => Neighbors(cell).Count(n => _flower[n]);

    public IEnumerable<int> Neighbors(int cell)
    {
        int x = cell % Columns, y = cell / Columns;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if ((dx != 0 || dy != 0) && x + dx >= 0 && x + dx < Columns && y + dy >= 0 && y + dy < Rows)
                    yield return (y + dy) * Columns + x + dx;
    }

    /// <summary>Opens a square, and spreads outward from squares with no flowers around them.</summary>
    public bool Dig(int cell)
    {
        if (IsOver || _open[cell] || _marked[cell]) return false;
        if (!_planted) Plant(cell);
        if (_flower[cell])
        {
            Trodden = cell;
            return true;
        }

        var waiting = new Stack<int>();
        waiting.Push(cell);
        while (waiting.Count > 0)
        {
            int next = waiting.Pop();
            if (_open[next]) continue;
            _open[next] = true;
            _marked[next] = false;
            if (Nearby(next) > 0) continue;
            foreach (int neighbor in Neighbors(next))
                if (!_open[neighbor]) waiting.Push(neighbor);
        }
        return true;
    }

    /// <summary>Adds or removes a marker where the player thinks a flower is.</summary>
    public bool ToggleMark(int cell)
    {
        if (IsOver || _open[cell]) return false;
        _marked[cell] = !_marked[cell];
        return true;
    }

    /// <summary>Places the flowers in exactly these squares; tests use this.</summary>
    public void PlantAt(params int[] cells)
    {
        if (_planted || cells.Distinct().Count() != Flowers) throw new InvalidOperationException();
        foreach (int cell in cells) _flower[cell] = true;
        _planted = true;
    }

    // Planting waits for the first dig, so that dig always opens a clear patch.
    private void Plant(int first)
    {
        var keepClear = new HashSet<int>(Neighbors(first)) { first };
        var spots = Enumerable.Range(0, CellCount).Where(c => !keepClear.Contains(c))
            .OrderBy(_ => _random.Next()).Take(Flowers);
        PlantAt(spots.ToArray());
    }
}
