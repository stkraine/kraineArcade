using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>The rules, with no Unity objects. Cells run left to right, top to bottom; 0 is the gap.</summary>
public class SlideBoard
{
    private readonly int[] _tiles;

    public int Size { get; }
    public int Moves { get; private set; }

    /// <summary>A solved board.</summary>
    public SlideBoard(int size)
    {
        Size = size;
        _tiles = Enumerable.Range(1, size * size).Select(n => n % (size * size)).ToArray();
    }

    /// <summary>A particular arrangement.</summary>
    public SlideBoard(int size, int[] tiles)
    {
        if (tiles.Length != size * size || !tiles.OrderBy(t => t).SequenceEqual(Enumerable.Range(0, size * size)))
            throw new ArgumentException("Not a " + size + "x" + size + " board.", nameof(tiles));
        Size = size;
        _tiles = (int[])tiles.Clone();
    }

    /// <summary>Shuffles by sliding the gap around, so the puzzle can always be solved.</summary>
    public static SlideBoard Shuffled(int size, int? seed = null)
    {
        var random = seed.HasValue ? new Random(seed.Value) : new Random();
        var board = new SlideBoard(size);
        int previous = -1;
        do
        {
            for (int i = 0; i < size * size * 20; i++)
            {
                int gap = board.Gap;
                var next = board.Neighbours(gap).Where(c => c != previous).ToArray();
                board.Swap(gap, next[random.Next(next.Length)]);
                previous = gap;
            }
        } while (board.IsSolved);
        return board;
    }

    public int Tile(int cell) => _tiles[cell];
    public int Gap => Array.IndexOf(_tiles, 0);
    public bool IsSolved => Enumerable.Range(0, _tiles.Length).All(i => _tiles[i] == (i + 1) % _tiles.Length);

    /// <summary>
    /// Slides the tapped tile, and any between it and the gap, one step toward the gap. Each tile
    /// moved counts as a move.
    /// </summary>
    /// <returns>False if the tile is not in the gap's row or column.</returns>
    public bool Tap(int cell)
    {
        if (IsSolved) return false;
        int gap = Gap;
        bool sameRow = cell / Size == gap / Size, sameColumn = cell % Size == gap % Size;
        if (cell == gap || (!sameRow && !sameColumn)) return false;
        int step = (sameRow ? 1 : Size) * Math.Sign(cell - gap);
        for (int at = gap; at != cell; at += step)
        {
            Swap(at, at + step);
            Moves++;
        }
        return true;
    }

    private IEnumerable<int> Neighbours(int cell)
    {
        if (cell % Size > 0) yield return cell - 1;
        if (cell % Size < Size - 1) yield return cell + 1;
        if (cell >= Size) yield return cell - Size;
        if (cell < Size * (Size - 1)) yield return cell + Size;
    }

    private void Swap(int a, int b) => (_tiles[a], _tiles[b]) = (_tiles[b], _tiles[a]);
}
