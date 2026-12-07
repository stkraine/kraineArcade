using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum SplashEventType { Thrown, Popped, Soaked, PlayerHit, Cleared }

public struct SplashEvent
{
    public SplashEventType Type;
    public Vector2 Position;
    public int Kind;
}

/// <summary>A toy cart: the player's (kind 0) or a computer opponent's (kinds 1-4).</summary>
public class SplashActor
{
    public int Kind;
    public Vector2 Position;
    /// <summary>Degrees, clockwise from pointing right (the field's y axis points down).</summary>
    public float AimAngle = 90f;
    public bool Alive = true;
    public float Cooldown;
    public float Turn;        // time left on the current wander or detour direction
    public Vector2 Heading;
    public Vector2 AimDirection => new Vector2(Mathf.Cos(AimAngle * Mathf.Deg2Rad), Mathf.Sin(AimAngle * Mathf.Deg2Rad));
}

public class SplashShot
{
    public Vector2 Position, Velocity;
    public int Bounces;
    public bool FromPlayer;
    public bool Alive = true;
    public float Age;
}

/// <summary>
/// The rules and movement, on a field 10 wide and 12 tall with y pointing down. Carts throw water balloons
/// that bounce off the walls once. Balloons from the player soak opponents; balloons from opponents
/// soak the player. Nothing else is harmed.
/// </summary>
public class SplashWorld
{
    public const int Width = 10, Height = 12;
    public const float ActorRadius = 0.4f, ShotRadius = 0.13f;
    public const float PlayerSpeed = 3.2f, PlayerShotSpeed = 7f;
    public const int MaxPlayerShots = 3;
    /// <summary>Opponents hold their fire for this long at the start of a stage.</summary>
    public const float Grace = 1.6f;

    private const float ShotLife = 7f;
    private const float MaxSubstep = 0.1f;

    private readonly bool[,] _walls = new bool[Width, Height];
    private readonly System.Random _random;

    public SplashActor Player { get; }
    public List<SplashActor> Enemies { get; } = new List<SplashActor>();
    public List<SplashShot> Shots { get; } = new List<SplashShot>();
    public List<SplashEvent> Events { get; } = new List<SplashEvent>();
    public float Time { get; private set; }
    public bool IsCleared { get; private set; }
    public bool PlayerWasHit { get; private set; }

    /// <summary>Rows of ten characters: # wall, P the player, 1-4 an opponent, . empty.</summary>
    public SplashWorld(string[] layout, System.Random random)
    {
        _random = random;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                char c = layout[y][x];
                var center = new Vector2(x + 0.5f, y + 0.5f);
                if (c == '#') _walls[x, y] = true;
                else if (c == 'P') Player = new SplashActor { Kind = 0, Position = center, AimAngle = -90f };
                else if (c >= '1' && c <= '4')
                    Enemies.Add(new SplashActor
                    {
                        Kind = c - '0', Position = center, AimAngle = 90f,
                        Cooldown = Grace + (float)random.NextDouble() * 1.2f
                    });
            }
    }

    public bool IsWall(int x, int y) => x < 0 || y < 0 || x >= Width || y >= Height || _walls[x, y];
    private bool SolidAt(float x, float y) => IsWall(Mathf.FloorToInt(x), Mathf.FloorToInt(y));
    public int PlayerShots => Shots.Count(s => s.Alive && s.FromPlayer);

    // ---- opponents' traits ------------------------------------------------------------------------------

    private static float Speed(int kind) => kind == 1 ? 0f : kind == 2 ? 1.1f : kind == 3 ? 1.5f : 1.7f;
    private static float ShotSpeed(int kind) => kind == 1 ? 3.6f : kind == 2 ? 4f : kind == 3 ? 4.2f : 6f;
    private static float Reload(int kind) => kind == 1 ? 2.6f : kind == 2 ? 2.2f : kind == 3 ? 2.0f : 3.0f;
    private static int MaxShots(int kind) => kind == 3 ? 2 : 1;
    private static float TurnSpeed(int kind) => kind == 1 ? 110f : 150f;

    // ---- the player's actions ---------------------------------------------------------------------------

    /// <summary>Throws a balloon towards a point; a point near an opponent is nudged onto it.</summary>
    public bool Throw(Vector2 target)
    {
        if (PlayerWasHit || Player.Cooldown > 0f || PlayerShots >= MaxPlayerShots) return false;
        var near = Enemies.Where(e => e.Alive && (e.Position - target).magnitude < 0.9f)
            .OrderBy(e => (e.Position - target).sqrMagnitude).FirstOrDefault();
        if (near != null) target = near.Position;
        var aim = target - Player.Position;
        if (aim.magnitude < 0.1f) return false;

        Player.AimAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        var direction = Player.AimDirection;
        var start = Player.Position + direction * 0.3f;
        if (SolidAt(start.x, start.y)) start = Player.Position;
        Shots.Add(new SplashShot { Position = start, Velocity = direction * PlayerShotSpeed, FromPlayer = true });
        Player.Cooldown = 0.3f;
        Events.Add(new SplashEvent { Type = SplashEventType.Thrown, Position = start });
        return true;
    }

    /// <summary>Where the FIRE button throws: the nearest opponent in sight, else straight ahead.</summary>
    public Vector2 AutoTarget()
    {
        var target = Enemies.Where(e => e.Alive && Clear(Player.Position, e.Position))
            .OrderBy(e => (e.Position - Player.Position).sqrMagnitude).FirstOrDefault();
        return target != null ? target.Position : Player.Position + Player.AimDirection * 3f;
    }

    // ---- the simulation ---------------------------------------------------------------------------------

    public void Step(float dt)
    {
        Time += dt;
        Player.Cooldown -= dt;
        foreach (var enemy in Enemies)
            if (enemy.Alive) UpdateEnemy(enemy, dt);
        Separate();
        UpdateShots(dt);

        if (!IsCleared && Enemies.All(e => !e.Alive))
        {
            IsCleared = true;
            Events.Add(new SplashEvent { Type = SplashEventType.Cleared, Position = Player.Position });
        }
    }

    /// <summary>Moves the player. Direction has length 0 to 1.</summary>
    public void MovePlayer(Vector2 direction, float dt)
    {
        if (PlayerWasHit || IsCleared || direction.sqrMagnitude < 0.0001f) return;
        direction = Vector2.ClampMagnitude(direction, 1f);
        Move(Player, direction * PlayerSpeed * dt);
        // The cart turns to face where it is heading, until a throw says otherwise.
        if (Player.Cooldown < -0.4f) Player.AimAngle = Mathf.MoveTowardsAngle(Player.AimAngle,
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, 360f * dt);
    }

    private void UpdateEnemy(SplashActor e, float dt)
    {
        e.Cooldown -= dt;
        var toPlayer = Player.Position - e.Position;
        float aimed = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
        e.AimAngle = Mathf.MoveTowardsAngle(e.AimAngle, aimed, TurnSpeed(e.Kind) * dt);

        float speed = Speed(e.Kind);
        if (speed > 0f)
        {
            e.Turn -= dt;
            if (e.Turn <= 0f)
            {
                // Chasers head for the player; the others wander.
                bool chase = e.Kind == 3 && toPlayer.magnitude > 3.2f;
                float angle = (float)_random.NextDouble() * Mathf.PI * 2f;
                e.Heading = chase ? toPlayer.normalized : new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                e.Turn = chase ? 0.5f : 1f + (float)_random.NextDouble() * 1.5f;
            }
            if (Move(e, e.Heading * speed * dt)) e.Turn = 0f; // bumped into something: choose again
        }

        if (e.Cooldown > 0f || Time < Grace || PlayerWasHit) return;
        if (Mathf.Abs(Mathf.DeltaAngle(e.AimAngle, aimed)) > 12f || !Clear(e.Position, Player.Position)) return;
        if (OwnShots(e) >= MaxShots(e.Kind)) return;

        var direction = e.AimDirection;
        Shots.Add(new SplashShot { Position = e.Position + direction * 0.45f, Velocity = direction * ShotSpeed(e.Kind) });
        _owners[Shots[Shots.Count - 1]] = e;
        e.Cooldown = Reload(e.Kind) + (float)_random.NextDouble() * 0.8f;
    }

    private readonly Dictionary<SplashShot, SplashActor> _owners = new Dictionary<SplashShot, SplashActor>();
    private int OwnShots(SplashActor e) => Shots.Count(s => s.Alive && _owners.TryGetValue(s, out var o) && o == e);

    /// <summary>True when a straight line between two points crosses no wall.</summary>
    public bool Clear(Vector2 a, Vector2 b)
    {
        int steps = Mathf.CeilToInt((b - a).magnitude / 0.15f);
        for (int i = 1; i < steps; i++)
        {
            var p = Vector2.Lerp(a, b, (float)i / steps);
            if (SolidAt(p.x, p.y)) return false;
        }
        return true;
    }

    /// <summary>Moves a cart, sliding along walls. Returns true when it was held up.</summary>
    private bool Move(SplashActor actor, Vector2 delta)
    {
        var before = actor.Position;
        actor.Position = Resolve(new Vector2(actor.Position.x + delta.x, actor.Position.y));
        actor.Position = Resolve(new Vector2(actor.Position.x, actor.Position.y + delta.y));
        return (actor.Position - before).magnitude < delta.magnitude * 0.5f;
    }

    private Vector2 Resolve(Vector2 p)
    {
        p.x = Mathf.Clamp(p.x, ActorRadius, Width - ActorRadius);
        p.y = Mathf.Clamp(p.y, ActorRadius, Height - ActorRadius);
        int cx = Mathf.FloorToInt(p.x), cy = Mathf.FloorToInt(p.y);
        for (int x = cx - 1; x <= cx + 1; x++)
            for (int y = cy - 1; y <= cy + 1; y++)
            {
                if (!IsWall(x, y)) continue;
                var closest = new Vector2(Mathf.Clamp(p.x, x, x + 1), Mathf.Clamp(p.y, y, y + 1));
                var away = p - closest;
                if (away.sqrMagnitude >= ActorRadius * ActorRadius || away.sqrMagnitude < 1e-8f) continue;
                p = closest + away.normalized * ActorRadius;
            }
        return p;
    }

    // Carts do not drive through each other.
    private void Separate()
    {
        var carts = Enemies.Where(e => e.Alive).Append(Player).ToList();
        for (int i = 0; i < carts.Count; i++)
            for (int j = i + 1; j < carts.Count; j++)
            {
                var gap = carts[j].Position - carts[i].Position;
                float distance = gap.magnitude;
                if (distance >= ActorRadius * 2f) continue;
                var push = (distance < 1e-4f ? Vector2.right : gap / distance) * (ActorRadius * 2f - distance) / 2f;
                carts[i].Position = Resolve(carts[i].Position - push);
                carts[j].Position = Resolve(carts[j].Position + push);
            }
    }

    private void UpdateShots(float dt)
    {
        foreach (var shot in Shots.ToList())
        {
            shot.Age += dt;
            int steps = Mathf.Max(1, Mathf.CeilToInt(shot.Velocity.magnitude * dt / MaxSubstep));
            for (int i = 0; i < steps && shot.Alive; i++) StepShot(shot, dt / steps);
            if (shot.Age > ShotLife) Pop(shot);
        }
        Shots.RemoveAll(s => !s.Alive);
    }

    private void StepShot(SplashShot shot, float dt)
    {
        var previous = shot.Position;
        var next = previous + shot.Velocity * dt;
        bool hitX = SolidAt(next.x, previous.y), hitY = SolidAt(previous.x, next.y);
        if (!hitX && !hitY && SolidAt(next.x, next.y)) hitX = hitY = true; // a corner
        var velocity = shot.Velocity;
        if (hitX) { velocity.x = -velocity.x; next.x = previous.x; }
        if (hitY) { velocity.y = -velocity.y; next.y = previous.y; }
        shot.Velocity = velocity;
        shot.Position = next;
        if (hitX || hitY)
        {
            // A balloon pops on the second wall it meets.
            if (++shot.Bounces > 1) { Pop(shot); return; }
        }

        if (shot.FromPlayer)
        {
            foreach (var enemy in Enemies)
            {
                if (!enemy.Alive || (enemy.Position - next).magnitude >= ActorRadius + ShotRadius) continue;
                enemy.Alive = false;
                shot.Alive = false;
                Events.Add(new SplashEvent { Type = SplashEventType.Soaked, Position = enemy.Position, Kind = enemy.Kind });
                return;
            }
            // Balloons meeting in the air pop each other.
            foreach (var other in Shots)
                if (other.Alive && !other.FromPlayer && (other.Position - next).magnitude < ShotRadius * 2.4f)
                {
                    Pop(other);
                    Pop(shot);
                    return;
                }
        }
        else if (!PlayerWasHit && (Player.Position - next).magnitude < ActorRadius + ShotRadius)
        {
            PlayerWasHit = true;
            shot.Alive = false;
            Events.Add(new SplashEvent { Type = SplashEventType.PlayerHit, Position = Player.Position });
        }
    }

    private void Pop(SplashShot shot)
    {
        if (!shot.Alive) return;
        shot.Alive = false;
        Events.Add(new SplashEvent { Type = SplashEventType.Popped, Position = shot.Position });
    }

    // ---- for tests --------------------------------------------------------------------------------------

    /// <summary>Puts a balloon in flight; for tests.</summary>
    public SplashShot AddShot(Vector2 position, Vector2 velocity, bool fromPlayer)
    {
        var shot = new SplashShot { Position = position, Velocity = velocity, FromPlayer = fromPlayer };
        Shots.Add(shot);
        return shot;
    }
}
