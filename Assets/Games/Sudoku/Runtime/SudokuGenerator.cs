using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Makes new puzzles. Every puzzle can be finished one certain number at a time, without guessing,
/// which also means it has exactly one answer.
/// </summary>
public static class SudokuGenerator
{
    public static SudokuBoard Create(SudokuLevel level, int? seed = null)
    {
        var random = seed.HasValue ? new Random(seed.Value) : new Random();
        var units = Units(level);
        var peers = Enumerable.Range(0, level.Size * level.Size)
            .Select(a => Enumerable.Range(0, level.Size * level.Size)
                .Where(b => SudokuBoard.SharesUnit(level, a, b)).ToArray())
            .ToArray();

        var puzzle = new int[level.Size * level.Size];
        Fill(puzzle, 0, level.Size, peers, random);

        // Remove numbers in random order while the puzzle can still be finished without guessing.
        int givens = puzzle.Length;
        foreach (int cell in Enumerable.Range(0, puzzle.Length).OrderBy(_ => random.Next()))
        {
            if (givens <= level.Givens) break;
            int kept = puzzle[cell];
            puzzle[cell] = 0;
            if (SolvableWithoutGuessing(level, puzzle, units, peers)) givens--;
            else puzzle[cell] = kept;
        }
        return new SudokuBoard(level, puzzle);
    }

    public static bool SolvableWithoutGuessing(SudokuLevel level, int[] puzzle) =>
        SolvableWithoutGuessing(level, puzzle, Units(level),
            Enumerable.Range(0, puzzle.Length)
                .Select(a => Enumerable.Range(0, puzzle.Length)
                    .Where(b => SudokuBoard.SharesUnit(level, a, b)).ToArray())
                .ToArray());

    private static bool SolvableWithoutGuessing(SudokuLevel level, int[] puzzle, List<int[]> units, int[][] peers)
    {
        var grid = (int[])puzzle.Clone();
        bool progress = true;
        while (progress)
        {
            progress = false;
            // A cell with only one possible number.
            for (int cell = 0; cell < grid.Length; cell++)
            {
                if (grid[cell] != 0) continue;
                var options = Enumerable.Range(1, level.Size).Where(v => Allowed(grid, peers[cell], v)).Take(2).ToArray();
                if (options.Length != 1) continue;
                grid[cell] = options[0];
                progress = true;
            }
            // A number with only one possible cell in a row, column or box.
            foreach (var unit in units)
                for (int value = 1; value <= level.Size; value++)
                {
                    if (unit.Any(c => grid[c] == value)) continue;
                    var spots = unit.Where(c => grid[c] == 0 && Allowed(grid, peers[c], value)).Take(2).ToArray();
                    if (spots.Length != 1) continue;
                    grid[spots[0]] = value;
                    progress = true;
                }
        }
        return grid.All(v => v != 0);
    }

    private static List<int[]> Units(SudokuLevel level)
    {
        var cells = Enumerable.Range(0, level.Size * level.Size).ToArray();
        return cells.GroupBy(c => c / level.Size)
            .Concat(cells.GroupBy(c => c % level.Size))
            .Concat(cells.GroupBy(c => c / level.Size / level.BoxRows * level.Size + c % level.Size / level.BoxColumns))
            .Select(g => g.ToArray())
            .ToList();
    }

    private static bool Allowed(int[] grid, int[] peers, int value)
    {
        foreach (int peer in peers)
            if (grid[peer] == value) return false;
        return true;
    }

    // Fills the grid with a random complete answer.
    private static bool Fill(int[] grid, int cell, int size, int[][] peers, Random random)
    {
        if (cell == grid.Length) return true;
        foreach (int value in Enumerable.Range(1, size).OrderBy(_ => random.Next()).ToArray())
        {
            if (!Allowed(grid, peers[cell], value)) continue;
            grid[cell] = value;
            if (Fill(grid, cell + 1, size, peers, random)) return true;
            grid[cell] = 0;
        }
        return false;
    }
}
