using System;
using System.Collections.Generic;
using UnityEngine;

public enum SnakeStep { Moved, Ate, Bumped, Won }

/// <summary>
/// Snake rules, independent of drawing. In gentle mode the snake comes out the other side
/// instead of hitting a wall. Cell (0,0) is bottom-left.
/// </summary>
public class SnakeGame
{
    public const int Width = 12;
    public const int Height = 15;
    public const int StartLength = 3;
    private const int MaxQueuedTurns = 2;

    private readonly System.Random _random;
    private readonly List<Vector2Int> _body = new List<Vector2Int>();
    private readonly List<Vector2Int> _turns = new List<Vector2Int>();

    /// <summary>Head first.</summary>
    public IReadOnlyList<Vector2Int> Body => _body;
    public Vector2Int Direction { get; private set; }
    public Vector2Int Food { get; private set; }
    public int FoodKind { get; private set; }
    public int Eaten { get; private set; }
    public bool Gentle { get; private set; }
    public bool IsOver { get; private set; }

    public SnakeGame(bool gentle, int? seed = null)
    {
        Gentle = gentle;
        _random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        for (int i = 0; i < StartLength; i++)
            _body.Add(new Vector2Int(Width / 2 - i, Height / 2));
        Direction = Vector2Int.right;
        PlaceFood();
    }

    /// <summary>Seconds between steps: slow to start, speeding up gradually to a limit.</summary>
    public float StepSeconds => Gentle
        ? Mathf.Max(0.22f, 0.36f - Eaten * 0.004f)
        : Mathf.Max(0.12f, 0.26f - Eaten * 0.006f);

    /// <summary>Queues a turn. Reversing onto the neck is ignored.</summary>
    public void Turn(Vector2Int direction)
    {
        var last = _turns.Count > 0 ? _turns[_turns.Count - 1] : Direction;
        if (_turns.Count >= MaxQueuedTurns || direction == last || direction == -last) return;
        _turns.Add(direction);
    }

    public void SetFood(Vector2Int cell) => Food = cell;

    public SnakeStep Step()
    {
        if (IsOver) return SnakeStep.Bumped;
        if (_turns.Count > 0)
        {
            Direction = _turns[0];
            _turns.RemoveAt(0);
        }

        var head = _body[0] + Direction;
        if (Gentle)
        {
            head = new Vector2Int((head.x + Width) % Width, (head.y + Height) % Height);
        }
        else if (head.x < 0 || head.x >= Width || head.y < 0 || head.y >= Height)
        {
            IsOver = true;
            return SnakeStep.Bumped;
        }

        bool eating = head == Food;
        // The tail moves out of the way unless the snake grows this step.
        int solid = eating ? _body.Count : _body.Count - 1;
        for (int i = 0; i < solid; i++)
        {
            if (_body[i] != head) continue;
            IsOver = true;
            return SnakeStep.Bumped;
        }

        _body.Insert(0, head);
        if (!eating)
        {
            _body.RemoveAt(_body.Count - 1);
            return SnakeStep.Moved;
        }

        Eaten++;
        if (_body.Count == Width * Height)
        {
            IsOver = true;
            return SnakeStep.Won;
        }
        PlaceFood();
        return SnakeStep.Ate;
    }

    private void PlaceFood()
    {
        var occupied = new HashSet<Vector2Int>(_body);
        var free = new List<Vector2Int>();
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (!occupied.Contains(new Vector2Int(x, y))) free.Add(new Vector2Int(x, y));
        if (free.Count == 0) return;
        Food = free[_random.Next(free.Count)];
        FoodKind = _random.Next(3);
    }
}
