using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>The stages: a few hand-made ones, then endless generated ones that get busier.</summary>
public static class SplashStages
{
    private const int PlayerColumn = 4, PlayerRow = 10;

    private static readonly string[][] Handmade =
    {
        new[] { // 1: one sleepy opponent
            "..........", "..........", "....1.....", "..........", "...####...", "..........",
            "..........", "..........", "..........", "..........", "....P.....", ".........." },
        new[] { // 2: two sleepy opponents behind blocks
            "..........", ".1......1.", "..........", "..##..##..", "..........", "..........",
            "...####...", "..........", "..........", "..........", "....P.....", ".........." },
        new[] { // 3: a wanderer and a sleeper
            "..........", "....1.....", "..........", "#........#", "#..2.....#", "#........#",
            "...####...", "..........", "..........", "..........", "....P.....", ".........." },
        new[] { // 4: a chaser
            "..........", "..........", "......3...", "..........", ".##....##.", "..........",
            "..........", ".##....##.", "..........", "..........", "....P.....", ".........." },
        new[] { // 5: two wanderers and a sleeper
            "....1.....", "..........", "..2....2..", "..........", "###....###", "..........",
            "..........", "...#..#...", "..........", "..........", "....P.....", ".........." },
        new[] { // 6: a sprinter and a chaser
            "..........", ".4......3.", "..........", "..........", "..#.##.#..", "..........",
            "..........", "..#....#..", "..........", "..........", "....P.....", ".........." },
    };

    public static string[] Layout(int stage)
    {
        if (stage >= 1 && stage <= Handmade.Length) return Handmade[stage - 1];
        // The same stage always looks the same, so a retry is fair.
        var random = new System.Random(stage * 7919);
        for (int attempt = 0; attempt < 200; attempt++)
        {
            var layout = Generate(stage, random);
            if (IsPlayable(layout)) return layout;
        }
        return Handmade[Handmade.Length - 1];
    }

    private static string[] Generate(int stage, System.Random random)
    {
        var grid = Enumerable.Range(0, SplashWorld.Height).Select(_ => Enumerable.Repeat('.', SplashWorld.Width).ToArray()).ToArray();

        int blocks = 5 + random.Next(4);
        for (int i = 0; i < blocks; i++)
        {
            bool across = random.Next(2) == 0;
            int length = 1 + random.Next(3), x = random.Next(SplashWorld.Width), y = 2 + random.Next(7);
            for (int k = 0; k < length; k++)
            {
                int cx = x + (across ? k : 0), cy = y + (across ? 0 : k);
                if (cx < SplashWorld.Width && cy <= 8) grid[cy][cx] = '#';
            }
        }

        int enemies = Mathf.Min(3 + (stage - 7) / 2, 8);
        int placed = 0;
        for (int tries = 0; tries < 200 && placed < enemies; tries++)
        {
            int x = random.Next(SplashWorld.Width), y = random.Next(0, 7);
            if (grid[y][x] != '.') continue;
            // Later stages bring in more of the busier kinds.
            int roll = random.Next(100);
            int kind = roll < 25 ? 1 : roll < 55 ? 2 : roll < 85 ? 3 : 4;
            grid[y][x] = (char)('0' + kind);
            placed++;
        }
        grid[PlayerRow][PlayerColumn] = 'P';
        return grid.Select(row => new string(row)).ToArray();
    }

    /// <summary>The player has room to start, and every opponent can be reached.</summary>
    public static bool IsPlayable(string[] layout)
    {
        if (layout.Length != SplashWorld.Height || layout.Any(r => r.Length != SplashWorld.Width)) return false;
        if (layout[PlayerRow][PlayerColumn] != 'P') return false;
        var seen = new bool[SplashWorld.Width, SplashWorld.Height];
        var queue = new Queue<(int x, int y)>();
        queue.Enqueue((PlayerColumn, PlayerRow));
        seen[PlayerColumn, PlayerRow] = true;
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= SplashWorld.Width || ny >= SplashWorld.Height) continue;
                if (seen[nx, ny] || layout[ny][nx] == '#') continue;
                seen[nx, ny] = true;
                queue.Enqueue((nx, ny));
            }
        }
        bool any = false;
        for (int y = 0; y < SplashWorld.Height; y++)
            for (int x = 0; x < SplashWorld.Width; x++)
                if (layout[y][x] >= '1' && layout[y][x] <= '4')
                {
                    any = true;
                    if (!seen[x, y]) return false;
                }
        return any;
    }
}
