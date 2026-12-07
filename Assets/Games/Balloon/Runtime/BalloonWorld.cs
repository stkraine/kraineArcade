using System;
using System.Collections.Generic;
using UnityEngine;

public enum BalloonEventType { StarCollected, Hit, Over }

public struct BalloonEvent
{
    public BalloonEventType Type;
    public Vector2 Position;
}

public class BalloonBird
{
    public Vector2 Position;
    public float Speed; // cells per second, negative flies left
}

public class BalloonStar
{
    public Vector2 Position;
}

/// <summary>
/// The rules of Balloon Float with no Unity scene: the balloon rises by itself, the player steers it
/// sideways, and it dodges birds and picks up stars. y is the height above the ground, going up.
/// </summary>
public class BalloonWorld
{
    public const float Width = 10f;
    public const float BalloonRadius = 0.45f;
    public const float BirdRadius = 0.5f;
    public const float StarRadius = 0.55f;
    public const float MaxSideSpeed = 5.5f;
    public const float SideAcceleration = 18f;
    public const float Grace = 1.6f;       // seconds of safety after a hit
    public const float SpawnAhead = 16f;   // keep this much generated above the balloon
    public const int StartLives = 3;
    public const int StarPoints = 10;

    public float X { get; private set; } = Width / 2f;
    public float Height { get; private set; }     // the balloon's height
    public float SideVelocity { get; private set; }
    public int Lives { get; private set; } = StartLives;
    public int Stars { get; private set; }
    public float Safe { get; private set; }       // seconds of safety left
    public bool IsOver => Lives <= 0;
    public int Metres => (int)Height;
    public int Score => Metres + Stars * StarPoints;
    public float Climb => Mathf.Min(4f, 2f + Height * 0.01f);

    public readonly List<BalloonBird> Birds = new List<BalloonBird>();
    public readonly List<BalloonStar> StarList = new List<BalloonStar>();
    public readonly List<BalloonEvent> Events = new List<BalloonEvent>();

    private readonly System.Random _random;
    private float _tilt;
    private float _spawnedTo = 6f;

    public BalloonWorld(System.Random random)
    {
        _random = random;
        Fill();
    }

    /// <summary>How hard to steer: -1 is full left, +1 full right.</summary>
    public void SetTilt(float tilt) => _tilt = Mathf.Clamp(tilt, -1f, 1f);

    private float Next(float low, float high) => low + (float)_random.NextDouble() * (high - low);

    // One row at a time, with a gap between rows that grows tighter as you climb.
    private void Fill()
    {
        while (_spawnedTo < Height + SpawnAhead)
        {
            float y = _spawnedTo;
            if (_random.NextDouble() < 0.75)
            {
                bool right = _random.Next(2) == 0;
                float speed = Mathf.Min(3.8f, Next(1.2f, 2.4f) + Height * 0.004f);
                Birds.Add(new BalloonBird
                {
                    Position = new Vector2(right ? -1.2f : Width + 1.2f, y),
                    Speed = right ? speed : -speed
                });
            }
            if (_random.NextDouble() < 0.7)
                StarList.Add(new BalloonStar
                {
                    Position = new Vector2(Next(1f, Width - 1f), y + Next(1.2f, 2.2f))
                });
            _spawnedTo += Next(3.4f, 5f - Mathf.Min(1f, Height / 400f));
        }
    }

    /// <summary>Test hook.</summary>
    public void AddBird(Vector2 position, float speed) =>
        Birds.Add(new BalloonBird { Position = position, Speed = speed });

    /// <summary>Test hook.</summary>
    public void AddStar(Vector2 position) => StarList.Add(new BalloonStar { Position = position });

    /// <summary>Test hook: removes everything that was generated.</summary>
    public void Clear()
    {
        Birds.Clear();
        StarList.Clear();
    }

    public void Step(float dt)
    {
        if (IsOver) return;
        // Small steps, so a long frame cannot skip past a bird.
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.05f));
        float h = dt / steps;
        for (int i = 0; i < steps && !IsOver; i++) Advance(h);
    }

    private void Advance(float h)
    {
        float target = _tilt * MaxSideSpeed;
        SideVelocity = Mathf.MoveTowards(SideVelocity, target, SideAcceleration * h);
        X += SideVelocity * h;
        // The sides of the sky are soft walls.
        float limit = BalloonRadius;
        if (X < limit) { X = limit; SideVelocity = Mathf.Max(0f, SideVelocity); }
        if (X > Width - limit) { X = Width - limit; SideVelocity = Mathf.Min(0f, SideVelocity); }

        Height += Climb * h;
        Safe = Mathf.Max(0f, Safe - h);

        foreach (var bird in Birds) bird.Position.x += bird.Speed * h;
        Birds.RemoveAll(b => b.Position.y < Height - 6f || b.Position.x < -3f || b.Position.x > Width + 3f);
        StarList.RemoveAll(s => s.Position.y < Height - 6f);

        var balloon = new Vector2(X, Height);
        for (int i = StarList.Count - 1; i >= 0; i--)
            if ((StarList[i].Position - balloon).sqrMagnitude <= (StarRadius + BalloonRadius) * (StarRadius + BalloonRadius))
            {
                Events.Add(new BalloonEvent { Type = BalloonEventType.StarCollected, Position = StarList[i].Position });
                StarList.RemoveAt(i);
                Stars++;
            }

        if (Safe <= 0f)
            foreach (var bird in Birds)
                if ((bird.Position - balloon).sqrMagnitude <= (BirdRadius + BalloonRadius) * (BirdRadius + BalloonRadius))
                {
                    Lives--;
                    Safe = Grace;
                    Events.Add(new BalloonEvent { Type = Lives <= 0 ? BalloonEventType.Over : BalloonEventType.Hit, Position = bird.Position });
                    break;
                }

        Fill();
    }
}
