using System;
using System.Collections.Generic;
using System.Linq;

public enum MergeDirection { Left, Right, Up, Down }

/// <summary>One tile's journey in a move, for the animation.</summary>
public struct TileSlide
{
    public int From, To;
    /// <summary>The tile's value before the move, as a power of two.</summary>
    public int Exponent;
    /// <summary>True when it joined another tile; the pair becomes Exponent + 1 at To.</summary>
    public bool Merged;
}

/// <summary>
/// The rules, on a 4x4 board. A cell holds 0 when empty, otherwise n for the tile 2^n.
/// Cells are numbered 0-15 row by row from the top left.
/// </summary>
public class MergeBoard
{
    public const int Size = 4;
    public const int CellCount = Size * Size;

    private int[] _cells = new int[CellCount];
    private int[] _before;
    private int _scoreBefore;
    private readonly Random _random;

    public int Score { get; private set; }
    public int Spawned { get; private set; } = -1;
    public List<TileSlide> Slides { get; } = new List<TileSlide>();
    public bool CanUndo => _before != null;
    public int HighestTile => _cells.Max();

    public MergeBoard(Random random)
    {
        _random = random;
        Spawn();
        Spawn();
        Spawned = -1;
    }

    /// <summary>A given position, for tests.</summary>
    public MergeBoard(int[] cells, Random random)
    {
        _random = random;
        cells.CopyTo(_cells, 0);
    }

    public int Cell(int index) => _cells[index];

    public bool IsOver => !_cells.Contains(0) && !HasMerge();

    private bool HasMerge()
    {
        for (int i = 0; i < CellCount; i++)
        {
            if (i % Size < Size - 1 && _cells[i] == _cells[i + 1]) return true;
            if (i < CellCount - Size && _cells[i] == _cells[i + Size]) return true;
        }
        return false;
    }

    /// <summary>The cells of one line, from the edge the tiles slide towards.</summary>
    private static int[] Line(MergeDirection direction, int k)
    {
        var line = new int[Size];
        for (int i = 0; i < Size; i++)
        {
            int j = direction == MergeDirection.Left || direction == MergeDirection.Up ? i : Size - 1 - i;
            line[i] = direction == MergeDirection.Left || direction == MergeDirection.Right ? k * Size + j : j * Size + k;
        }
        return line;
    }

    /// <summary>Slides everything one way; returns false, changing nothing, when no tile moves.</summary>
    public bool Move(MergeDirection direction)
    {
        var after = new int[CellCount];
        var slides = new List<TileSlide>();
        int gained = 0;
        for (int k = 0; k < Size; k++)
        {
            var line = Line(direction, k);
            int put = 0;
            int pending = -1; // the cell of a tile that could still be merged into
            foreach (int cell in line)
            {
                int value = _cells[cell];
                if (value == 0) continue;
                if (pending >= 0 && after[line[put - 1]] == value && pending == put - 1)
                {
                    after[line[put - 1]] = value + 1;
                    gained += 1 << (value + 1);
                    slides.Add(new TileSlide { From = cell, To = line[put - 1], Exponent = value, Merged = true });
                    pending = -1;
                    continue;
                }
                after[line[put]] = value;
                slides.Add(new TileSlide { From = cell, To = line[put], Exponent = value });
                pending = put;
                put++;
            }
        }
        if (after.SequenceEqual(_cells)) return false;

        _before = (int[])_cells.Clone();
        _scoreBefore = Score;
        _cells = after;
        Score += gained;
        Slides.Clear();
        Slides.AddRange(slides);
        Spawn();
        return true;
    }

    private void Spawn()
    {
        var empty = Enumerable.Range(0, CellCount).Where(i => _cells[i] == 0).ToList();
        if (empty.Count == 0) { Spawned = -1; return; }
        Spawned = empty[_random.Next(empty.Count)];
        _cells[Spawned] = _random.Next(10) == 0 ? 2 : 1;
    }

    /// <summary>Takes back the last move, once.</summary>
    public void Undo()
    {
        if (_before == null) return;
        _cells = _before;
        Score = _scoreBefore;
        _before = null;
        Spawned = -1;
        Slides.Clear();
    }
}
