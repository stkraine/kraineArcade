using System;
using UnityEngine;

public enum BrickEvent { None, Wall, Paddle, Brick, LevelCleared, LostBall, GameOver }

/// <summary>
/// The rules and ball movement, in a field 100 wide and 120 tall with y pointing up.
/// </summary>
public class BrickGame
{
    public const float Width = 100f, Height = 120f;
    public const int Columns = 8, Rows = 6;
    public const float BrickWidth = 12f, BrickHeight = 6f;
    public const float SideMargin = (Width - Columns * BrickWidth) / 2f;
    public const float BricksTop = 108f;
    public const float BallRadius = 2f;
    public const float PaddleY = 8f, PaddleHeight = 3f;
    public const float WidePaddle = 28f, NarrowPaddle = 18f;
    public const int StartLives = 3;

    private const float StartSpeed = 55f, SpeedPerLevel = 5f, TopSpeed = 85f;
    private const float MaxAngle = 60f; // from straight up
    private const float MaxStep = 0.8f; // short enough that the ball cannot skip over anything

    public readonly bool[,] Bricks = new bool[Columns, Rows]; // row 0 is the top
    public float PaddleWidth { get; }
    public float PaddleX { get; private set; } = Width / 2f;
    public Vector2 Ball { get; private set; }
    public Vector2 Velocity { get; private set; }
    /// <summary>True while the ball rests on the paddle.</summary>
    public bool IsHeld { get; private set; }
    public int Level { get; private set; } = 1;
    public int Lives { get; private set; } = StartLives;
    public int Score { get; private set; }
    public int Remaining { get; private set; }
    public bool IsOver => Lives <= 0;
    public float Speed => Mathf.Min(StartSpeed + (Level - 1) * SpeedPerLevel, TopSpeed);

    public BrickGame(bool wide = true)
    {
        PaddleWidth = wide ? WidePaddle : NarrowPaddle;
        BuildLevel();
        Hold();
    }

    /// <summary>The area a brick covers.</summary>
    public static Rect BrickRect(int column, int row) => new Rect(
        SideMargin + column * BrickWidth, BricksTop - (row + 1) * BrickHeight, BrickWidth, BrickHeight);

    // Four patterns that repeat: full wall, pyramid, checkers, stripes.
    private static bool HasBrick(int level, int column, int row)
    {
        switch ((level - 1) % 4)
        {
            case 0: return row < 4;
            case 1: return Mathf.Abs(2 * column - (Columns - 1)) <= 2 * row + 1;
            case 2: return (column + row) % 2 == 0;
            default: return row % 2 == 0;
        }
    }

    private void BuildLevel()
    {
        Remaining = 0;
        for (int c = 0; c < Columns; c++)
            for (int r = 0; r < Rows; r++)
                if (Bricks[c, r] = HasBrick(Level, c, r)) Remaining++;
    }

    private void Hold()
    {
        IsHeld = true;
        Velocity = Vector2.zero;
        Ball = new Vector2(PaddleX, PaddleY + PaddleHeight / 2f + BallRadius);
    }

    public void MovePaddle(float x)
    {
        if (IsOver) return;
        PaddleX = Mathf.Clamp(x, PaddleWidth / 2f, Width - PaddleWidth / 2f);
        if (IsHeld) Hold();
    }

    public void Launch()
    {
        if (!IsHeld || IsOver) return;
        IsHeld = false;
        Velocity = Direction(20f) * Speed;
    }

    /// <summary>Places the ball in flight; for tests.</summary>
    public void SetBall(Vector2 position, Vector2 velocity)
    {
        IsHeld = false;
        Ball = position;
        Velocity = velocity;
    }

    private static Vector2 Direction(float degreesFromUp) =>
        new Vector2(Mathf.Sin(degreesFromUp * Mathf.Deg2Rad), Mathf.Cos(degreesFromUp * Mathf.Deg2Rad));

    /// <summary>Advances time; returns the most important thing that happened.</summary>
    public BrickEvent Step(float seconds)
    {
        var result = BrickEvent.None;
        if (IsHeld || IsOver) return result;
        int steps = Mathf.Max(1, Mathf.CeilToInt(Velocity.magnitude * seconds / MaxStep));
        float dt = seconds / steps;
        for (int i = 0; i < steps && !IsHeld; i++)
        {
            var happened = SubStep(dt);
            if (happened > result) result = happened;
        }
        return result;
    }

    private BrickEvent SubStep(float dt)
    {
        var p = Ball + Velocity * dt;
        var v = Velocity;
        var result = BrickEvent.None;

        if (p.x < BallRadius) { p.x = BallRadius; v.x = Mathf.Abs(v.x); result = BrickEvent.Wall; }
        if (p.x > Width - BallRadius) { p.x = Width - BallRadius; v.x = -Mathf.Abs(v.x); result = BrickEvent.Wall; }
        if (p.y > Height - BallRadius) { p.y = Height - BallRadius; v.y = -Mathf.Abs(v.y); result = BrickEvent.Wall; }

        float top = PaddleY + PaddleHeight / 2f;
        if (v.y < 0 && p.y - BallRadius <= top && p.y >= PaddleY &&
            Mathf.Abs(p.x - PaddleX) <= PaddleWidth / 2f + BallRadius)
        {
            // Where it lands on the paddle decides the way it leaves, so the player can aim.
            float offset = Mathf.Clamp((p.x - PaddleX) / (PaddleWidth / 2f), -1f, 1f);
            v = Direction(offset * MaxAngle) * Speed;
            p.y = top + BallRadius;
            result = BrickEvent.Paddle;
        }

        if (HitBrick(p, ref v)) result = Remaining > 0 ? BrickEvent.Brick : BrickEvent.LevelCleared;

        Ball = p;
        Velocity = v;

        if (result == BrickEvent.LevelCleared)
        {
            Level++;
            BuildLevel();
            Hold();
        }
        else if (p.y < -BallRadius)
        {
            Lives--;
            Hold();
            return IsOver ? BrickEvent.GameOver : BrickEvent.LostBall;
        }
        return result;
    }

    // Breaks at most one brick, the one the ball overlaps most, and bounces off its nearest side.
    private bool HitBrick(Vector2 p, ref Vector2 v)
    {
        int column = -1, row = -1;
        float nearest = BallRadius * BallRadius;
        Vector2 away = Vector2.zero;
        for (int c = 0; c < Columns; c++)
            for (int r = 0; r < Rows; r++)
            {
                if (!Bricks[c, r]) continue;
                var rect = BrickRect(c, r);
                var offset = p - new Vector2(Mathf.Clamp(p.x, rect.xMin, rect.xMax),
                                             Mathf.Clamp(p.y, rect.yMin, rect.yMax));
                if (offset.sqrMagnitude >= nearest) continue;
                nearest = offset.sqrMagnitude;
                away = offset != Vector2.zero ? offset : p - rect.center;
                column = c;
                row = r;
            }
        if (column < 0) return false;

        if (Math.Abs(away.x) > Math.Abs(away.y)) v.x = Mathf.Abs(v.x) * Mathf.Sign(away.x);
        else v.y = Mathf.Abs(v.y) * Mathf.Sign(away.y);
        Bricks[column, row] = false;
        Remaining--;
        Score++;
        return true;
    }
}
