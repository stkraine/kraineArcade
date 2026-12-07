using System;
using System.Collections.Generic;
using UnityEngine;

public enum PondTerrain { Grass, Road, Water }

public enum PondEventType { Hopped, Crashed, Splashed, Reached }

public struct PondEvent
{
    public PondEventType Type;
    public Vector2 Position; // centre of the frog, in cells (y down)
}

/// <summary>One row of cars or logs. Items are the left edges of the cars or logs.</summary>
public class PondLane
{
    public int Row;
    public PondTerrain Terrain;
    public float Speed;  // cells per second, negative moves left
    public float Length; // cells
    public float Period; // items wrap round this distance
    public readonly List<float> Items = new List<float>();
}

/// <summary>
/// The rules of Pond Hop with no Unity scene: a frog crosses a road and then a river.
/// Cars crush the frog, water drowns it, and logs carry it along. Rows run top (goal) to bottom (start).
/// </summary>
public class PondWorld
{
    public const int Cols = 9, Rows = 11;
    public const int GoalRow = 0, StartRow = 10;
    public const float FrogMargin = 0.2f;   // the frog is a bit narrower than a cell
    public const float LogMargin = 0.1f;    // it may overhang a log's end slightly

    public int Level { get; }
    public IReadOnlyList<PondLane> Lanes => _lanes;
    public float FrogX { get; private set; }
    public int FrogRow { get; private set; }
    public bool FrogAlive { get; private set; }
    public bool IsReached { get; private set; }
    public readonly List<PondEvent> Events = new List<PondEvent>();

    private readonly List<PondLane> _lanes = new List<PondLane>();
    private readonly PondLane[] _byRow = new PondLane[Rows];

    public PondWorld(int level, System.Random random)
    {
        Level = Math.Max(1, level);
        for (int row = 1; row < Rows - 1; row++)
        {
            if (TerrainOf(row) == PondTerrain.Grass) continue;
            var lane = Build(row, random);
            _lanes.Add(lane);
            _byRow[row] = lane;
        }
        Respawn();
    }

    public static PondTerrain TerrainOf(int row)
    {
        if (row >= 6 && row <= 9) return PondTerrain.Road;
        if (row >= 1 && row <= 4) return PondTerrain.Water;
        return PondTerrain.Grass;
    }

    public PondLane LaneAt(int row) => row >= 0 && row < Rows ? _byRow[row] : null;

    private PondLane Build(int row, System.Random random)
    {
        var terrain = TerrainOf(row);
        bool right = (row % 2 == 0) ^ (Level % 2 == 0 && random.Next(2) == 0);
        var lane = new PondLane { Row = row, Terrain = terrain };
        float gap, speed;
        if (terrain == PondTerrain.Road)
        {
            lane.Length = random.NextDouble() < 0.35 ? 2f : 1f;
            speed = Mathf.Min(4.2f, (1.0f + (float)random.NextDouble() * 0.9f) * (1f + 0.07f * Level));
            gap = Mathf.Max(1.9f, 2.6f - 0.05f * Level);
        }
        else
        {
            lane.Length = Mathf.Max(2, 3 - Level / 5);
            speed = Mathf.Min(2.6f, (0.7f + (float)random.NextDouble() * 0.7f) * (1f + 0.05f * Level));
            gap = Mathf.Min(2.4f, 1.6f + 0.04f * Level);
        }
        lane.Speed = right ? speed : -speed;
        lane.Period = Cols + lane.Length + 2f;
        int most = Mathf.Max(1, Mathf.FloorToInt(lane.Period / (lane.Length + gap)));
        int count = terrain == PondTerrain.Road
            ? Mathf.Clamp(1 + Level / 2 + random.Next(2), 2, most)
            : Mathf.Max(2, Mathf.RoundToInt(lane.Period / (lane.Length + gap)));
        float offset = (float)random.NextDouble() * lane.Period;
        for (int i = 0; i < count; i++)
            lane.Items.Add(Wrap(lane, offset + i * lane.Period / count));
        return lane;
    }

    // Items live in [-(Length + 1), Cols + 1), which is exactly one period wide.
    private static float Wrap(PondLane lane, float value)
    {
        float low = -(lane.Length + 1f);
        float shifted = (value - low) % lane.Period;
        if (shifted < 0f) shifted += lane.Period;
        return low + shifted;
    }

    /// <summary>Puts the frog back at the start.</summary>
    public void Respawn()
    {
        FrogX = (Cols - 1) / 2f;
        FrogRow = StartRow;
        FrogAlive = true;
        IsReached = false;
    }

    /// <summary>Test hook: adds a car or log with its left edge at x.</summary>
    public void AddItem(int row, float x) => _byRow[row].Items.Add(x);

    /// <summary>Test hook: places the frog.</summary>
    public void PlaceFrog(float x, int row)
    {
        FrogX = x;
        FrogRow = row;
        FrogAlive = true;
        IsReached = false;
    }

    private Vector2 FrogCentre => new Vector2(FrogX + 0.5f, FrogRow + 0.5f);

    /// <summary>One hop. Returns false if it was not allowed.</summary>
    public bool Hop(int dx, int dy)
    {
        if (!FrogAlive || IsReached) return false;
        int row = FrogRow + dy;
        float x = FrogX + dx;
        if (row < GoalRow || row > StartRow || x < 0f || x > Cols - 1) return false;
        FrogRow = row;
        FrogX = x;
        // On firm ground the frog lines up with the grid.
        if (TerrainOf(row) != PondTerrain.Water && dy != 0) FrogX = Mathf.Round(FrogX);
        Events.Add(new PondEvent { Type = PondEventType.Hopped, Position = FrogCentre });
        Resolve();
        return true;
    }

    public void Step(float dt)
    {
        // Small steps, so a fast car cannot jump over the frog.
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.05f));
        float h = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            foreach (var lane in _lanes)
                for (int k = 0; k < lane.Items.Count; k++)
                    lane.Items[k] = Wrap(lane, lane.Items[k] + lane.Speed * h);
            Carry(h);
            Resolve();
        }
    }

    private void Carry(float h)
    {
        if (!FrogAlive || IsReached) return;
        var lane = _byRow[FrogRow];
        if (lane == null || lane.Terrain != PondTerrain.Water) return;
        if (LogUnderFrog(lane)) FrogX += lane.Speed * h;
    }

    private bool LogUnderFrog(PondLane lane)
    {
        float centre = FrogX + 0.5f;
        foreach (float left in lane.Items)
            if (centre >= left - LogMargin && centre <= left + lane.Length + LogMargin) return true;
        return false;
    }

    private void Resolve()
    {
        if (!FrogAlive || IsReached) return;
        if (FrogRow == GoalRow)
        {
            IsReached = true;
            Events.Add(new PondEvent { Type = PondEventType.Reached, Position = FrogCentre });
            return;
        }
        var lane = _byRow[FrogRow];
        if (lane == null) return;
        if (lane.Terrain == PondTerrain.Road)
        {
            float from = FrogX + FrogMargin, to = FrogX + 1f - FrogMargin;
            foreach (float left in lane.Items)
                if (to > left + 0.05f && from < left + lane.Length - 0.05f)
                {
                    FrogAlive = false;
                    Events.Add(new PondEvent { Type = PondEventType.Crashed, Position = FrogCentre });
                    return;
                }
        }
        else if (!LogUnderFrog(lane) || FrogX + 0.5f < 0f || FrogX + 0.5f > Cols)
        {
            FrogAlive = false;
            Events.Add(new PondEvent { Type = PondEventType.Splashed, Position = FrogCentre });
        }
    }
}
