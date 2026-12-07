using System;
using System.Collections.Generic;
using UnityEngine;

public enum MarbleEventType { Fell, Reached }

public struct MarbleEvent
{
    public MarbleEventType Type;
    public Vector2 Position;
}

public enum MarbleState { Rolling, Fell, Reached }

/// <summary>
/// The rules of Marble Maze with no Unity scene: tilting the board rolls a marble through a maze,
/// round holes swallow it, and the goal ends the level. Units are cells; y runs down the screen.
/// Tiles: '#' wall, '.' floor, 'o' hole, 'S' start, 'G' goal.
/// </summary>
public class MarbleWorld
{
    public const int Cols = 9, Rows = 11;
    public const float Radius = 0.28f;
    public const float HoleRadius = 0.3f;
    public const float GoalRadius = 0.32f;
    public const float Accel = 15f;       // cells per second squared at full tilt
    public const float Drag = 1.8f;       // how quickly the marble slows down
    public const float MaxSpeed = 6.5f;
    public const float Bounce = 0.3f;

    public int Level { get; }
    public Vector2 Position { get; private set; }
    public Vector2 Velocity { get; private set; }
    public MarbleState State { get; private set; } = MarbleState.Rolling;
    public Vector2 FellInto { get; private set; }
    public Vector2 StartCentre { get; }
    public Vector2 GoalCentre { get; }
    public readonly List<MarbleEvent> Events = new List<MarbleEvent>();

    private readonly char[,] _tiles = new char[Cols, Rows];
    private Vector2 _tilt;

    public MarbleWorld(int level)
    {
        Level = Math.Max(1, level);
        Generate();
        StartCentre = new Vector2(1.5f, 1.5f);
        GoalCentre = new Vector2(Cols - 1.5f, Rows - 1.5f);
        _tiles[1, 1] = 'S';
        _tiles[Cols - 2, Rows - 2] = 'G';
        Respawn();
    }

    public char TileAt(int x, int y) =>
        x < 0 || y < 0 || x >= Cols || y >= Rows ? '#' : _tiles[x, y];

    public bool IsWall(int x, int y) => TileAt(x, y) == '#';

    public IEnumerable<Vector2Int> Holes()
    {
        for (int x = 0; x < Cols; x++)
            for (int y = 0; y < Rows; y++)
                if (_tiles[x, y] == 'o') yield return new Vector2Int(x, y);
    }

    /// <summary>The tilt of the board: x leans right and y leans down the screen, each from -1 to 1.</summary>
    public void SetTilt(Vector2 tilt) => _tilt = Vector2.ClampMagnitude(tilt, 1f);

    public void Respawn()
    {
        Position = StartCentre;
        Velocity = Vector2.zero;
        State = MarbleState.Rolling;
    }

    /// <summary>Test hook.</summary>
    public void Place(Vector2 position)
    {
        Position = position;
        Velocity = Vector2.zero;
        State = MarbleState.Rolling;
    }

    private void Generate()
    {
        var random = new System.Random(Level * 7919 + 13);
        for (int x = 0; x < Cols; x++)
            for (int y = 0; y < Rows; y++) _tiles[x, y] = '#';

        // A maze of (Cols-1)/2 by (Rows-1)/2 rooms, carved by a depth-first walk.
        int rooms = (Cols - 1) / 2, rows = (Rows - 1) / 2;
        var seen = new bool[rooms, rows];
        var stack = new Stack<Vector2Int>();
        stack.Push(Vector2Int.zero);
        seen[0, 0] = true;
        _tiles[1, 1] = '.';
        var steps = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
        while (stack.Count > 0)
        {
            var at = stack.Peek();
            var options = new List<Vector2Int>();
            foreach (var s in steps)
            {
                var to = at + s;
                if (to.x >= 0 && to.y >= 0 && to.x < rooms && to.y < rows && !seen[to.x, to.y]) options.Add(s);
            }
            if (options.Count == 0) { stack.Pop(); continue; }
            var step = options[random.Next(options.Count)];
            var next = at + step;
            _tiles[2 * at.x + 1 + step.x, 2 * at.y + 1 + step.y] = '.';
            _tiles[2 * next.x + 1, 2 * next.y + 1] = '.';
            seen[next.x, next.y] = true;
            stack.Push(next);
        }

        // Early levels get a few extra doorways, so there is more than one way round.
        int extra = Mathf.Max(0, 7 - Level);
        for (int attempt = 0; extra > 0 && attempt < 200; attempt++)
        {
            int x = 1 + random.Next(Cols - 2), y = 1 + random.Next(Rows - 2);
            if (x % 2 == y % 2 || _tiles[x, y] != '#') continue; // only the walls between two rooms
            _tiles[x, y] = '.';
            extra--;
        }

        // Holes go anywhere that is not on the shortest way through, and not right next to the start.
        var path = ShortestPath();
        var candidates = new List<Vector2Int>();
        for (int x = 1; x < Cols - 1; x++)
            for (int y = 1; y < Rows - 1; y++)
                if (_tiles[x, y] == '.' && !path.Contains(new Vector2Int(x, y))
                    && Mathf.Abs(x - 1) + Mathf.Abs(y - 1) > 2
                    && Mathf.Abs(x - (Cols - 2)) + Mathf.Abs(y - (Rows - 2)) > 2)
                    candidates.Add(new Vector2Int(x, y));
        int holes = Mathf.Min(1 + Level, 9, candidates.Count);
        for (int i = 0; i < holes; i++)
        {
            int pick = random.Next(candidates.Count);
            _tiles[candidates[pick].x, candidates[pick].y] = 'o';
            candidates.RemoveAt(pick);
        }
    }

    /// <summary>The tiles of one shortest way, in order from the start to the goal,, with no holes in the way.</summary>
    public List<Vector2Int> ShortestPath()
    {
        var from = new Dictionary<Vector2Int, Vector2Int>();
        var queue = new Queue<Vector2Int>();
        var start = new Vector2Int(1, 1);
        var goal = new Vector2Int(Cols - 2, Rows - 2);
        queue.Enqueue(start);
        from[start] = start;
        var steps = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
        while (queue.Count > 0)
        {
            var at = queue.Dequeue();
            if (at == goal) break;
            foreach (var s in steps)
            {
                var to = at + s;
                if (from.ContainsKey(to) || TileAt(to.x, to.y) == '#' || TileAt(to.x, to.y) == 'o') continue;
                from[to] = at;
                queue.Enqueue(to);
            }
        }
        var path = new List<Vector2Int>();
        if (!from.ContainsKey(goal)) return path;
        for (var at = goal; at != start; at = from[at]) path.Add(at);
        path.Add(start);
        path.Reverse(); // from the start to the goal
        return path;
    }

    public void Step(float dt)
    {
        if (State != MarbleState.Rolling) return;
        // Small steps keep a fast marble from passing through a wall.
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.01f));
        float h = dt / steps;
        for (int i = 0; i < steps && State == MarbleState.Rolling; i++) Advance(h);
    }

    private void Advance(float h)
    {
        var velocity = Velocity + _tilt * Accel * h;
        velocity *= Mathf.Exp(-Drag * h);
        velocity = Vector2.ClampMagnitude(velocity, MaxSpeed);
        var position = Position + velocity * h;

        // Push out of any wall the marble is touching, and bounce a little.
        int cx = Mathf.FloorToInt(position.x), cy = Mathf.FloorToInt(position.y);
        for (int x = cx - 1; x <= cx + 1; x++)
            for (int y = cy - 1; y <= cy + 1; y++)
            {
                if (!IsWall(x, y)) continue;
                var near = new Vector2(Mathf.Clamp(position.x, x, x + 1), Mathf.Clamp(position.y, y, y + 1));
                var away = position - near;
                float distance = away.magnitude;
                if (distance >= Radius) continue;
                Vector2 normal;
                if (distance < 0.0001f)
                {
                    // Centre inside the wall: leave by the nearest face.
                    float left = position.x - x, right = x + 1 - position.x, up = position.y - y, down = y + 1 - position.y;
                    float best = Mathf.Min(Mathf.Min(left, right), Mathf.Min(up, down));
                    normal = best == left ? Vector2.left : best == right ? Vector2.right : best == up ? Vector2.up : Vector2.down;
                    position = near + normal * Radius;
                }
                else
                {
                    normal = away / distance;
                    position = near + normal * Radius;
                }
                float into = Vector2.Dot(velocity, normal);
                if (into < 0f) velocity -= (1f + Bounce) * into * normal;
            }

        Position = position;
        Velocity = velocity;

        var tile = new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));
        if (TileAt(tile.x, tile.y) == 'o')
        {
            var centre = new Vector2(tile.x + 0.5f, tile.y + 0.5f);
            if ((position - centre).magnitude < HoleRadius)
            {
                State = MarbleState.Fell;
                FellInto = centre;
                Events.Add(new MarbleEvent { Type = MarbleEventType.Fell, Position = centre });
                return;
            }
        }
        if ((position - GoalCentre).magnitude < GoalRadius)
        {
            State = MarbleState.Reached;
            Events.Add(new MarbleEvent { Type = MarbleEventType.Reached, Position = GoalCentre });
        }
    }
}
