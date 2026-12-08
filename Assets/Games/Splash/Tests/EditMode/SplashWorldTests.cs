using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

[TestFixture]
public class SplashWorldTests
{
    private static string[] Empty(params (int x, int y, char c)[] marks)
    {
        var rows = Enumerable.Range(0, 12).Select(_ => new string('.', 10).ToCharArray()).ToArray();
        rows[10][4] = 'P';
        foreach (var (x, y, c) in marks) rows[y][x] = c;
        return rows.Select(r => new string(r)).ToArray();
    }

    private static SplashWorld World(params (int x, int y, char c)[] marks) => new SplashWorld(Empty(marks), new System.Random(1));

    private static void Run(SplashWorld world, float seconds)
    {
        for (float t = 0; t < seconds; t += 0.02f) world.Step(0.02f);
    }

    [Test]
    public void PlayerStartsWhereMarkedAndOpponentsWhereMarked()
    {
        var world = World((3, 2, '2'), (7, 4, '1'));
        Assert.AreEqual(new Vector2(4.5f, 10.5f), world.Player.Position);
        Assert.AreEqual(2, world.Enemies.Count);
        Assert.AreEqual(2, world.Enemies[0].Kind);
    }

    [Test]
    public void WallsStopTheCartAndTheFieldEdgeToo()
    {
        var world = World((4, 8, '#'));
        for (int i = 0; i < 100; i++) world.MovePlayer(Vector2.up, 0.05f);
        Assert.GreaterOrEqual(world.Player.Position.y, 9f + SplashWorld.ActorRadius - 0.001f, "Held up by the block.");
        for (int i = 0; i < 200; i++) world.MovePlayer(Vector2.right, 0.05f);
        Assert.LessOrEqual(world.Player.Position.x, SplashWorld.Width - SplashWorld.ActorRadius + 0.001f);
    }

    [Test]
    public void ABalloonBouncesOnceThenPops()
    {
        var world = World();
        var shot = world.AddShot(new Vector2(1f, 5.5f), new Vector2(-6f, 0f), true);
        Run(world, 0.4f);
        Assert.IsTrue(shot.Alive);
        Assert.Greater(shot.Velocity.x, 0f, "It came back off the wall.");
        Run(world, 3f);
        Assert.IsFalse(shot.Alive, "It pops on the second wall.");
    }

    [Test]
    public void APlayerBalloonSoaksAnOpponentAndClearsTheStage()
    {
        var world = World((4, 3, '1'));
        world.Throw(world.Enemies[0].Position);
        Run(world, 2f);
        Assert.IsFalse(world.Enemies[0].Alive);
        Assert.IsTrue(world.IsCleared);
        Assert.IsTrue(world.Events.Any(e => e.Type == SplashEventType.Soaked));
        Assert.IsTrue(world.Events.Any(e => e.Type == SplashEventType.Cleared));
    }

    [Test]
    public void ABalloonFromAnOpponentSoaksThePlayerButNotOtherOpponents()
    {
        var world = World((4, 3, '1'), (4, 6, '1'));
        world.AddShot(new Vector2(4.5f, 2.5f), new Vector2(0f, 4f), false);
        world.AddShot(new Vector2(4.5f, 5f), new Vector2(0f, 4f), false);
        Run(world, 0.6f);
        Assert.IsTrue(world.Enemies.All(e => e.Alive), "No harm to other opponents.");
        world.AddShot(new Vector2(4.5f, 8f), new Vector2(0f, 4f), false);
        Run(world, 1.5f);
        Assert.IsTrue(world.PlayerWasHit);
    }

    [Test]
    public void PlayersOwnBalloonsNeverHurtThePlayer()
    {
        var world = World();
        world.AddShot(world.Player.Position + new Vector2(0f, -0.2f), new Vector2(0f, 1f), true);
        Run(world, 1f);
        Assert.IsFalse(world.PlayerWasHit);
    }

    [Test]
    public void BalloonsMeetingInTheAirPopEachOther()
    {
        var world = World();
        var mine = world.AddShot(new Vector2(5f, 6f), new Vector2(0f, 4f), true);
        var theirs = world.AddShot(new Vector2(5f, 7f), new Vector2(0f, -4f), false);
        Run(world, 0.5f);
        Assert.IsFalse(mine.Alive);
        Assert.IsFalse(theirs.Alive);
    }

    [Test]
    public void OnlyThreePlayerBalloonsAtOnceAndThrowsAreSpacedOut()
    {
        var world = World();
        Assert.IsTrue(world.Throw(new Vector2(4.5f, 2f)));
        Assert.IsFalse(world.Throw(new Vector2(4.5f, 2f)), "Still reloading.");
        for (int i = 0; i < 3; i++) world.Step(0.2f);
        Assert.IsTrue(world.Throw(new Vector2(4.5f, 2f)));
        for (int i = 0; i < 3; i++) world.Step(0.2f);
        Assert.IsTrue(world.Throw(new Vector2(4.5f, 2f)));
        for (int i = 0; i < 3; i++) world.Step(0.05f);
        Assert.AreEqual(3, world.PlayerShots);
        for (int i = 0; i < 3; i++) world.Step(0.1f);
        Assert.IsFalse(world.Throw(new Vector2(4.5f, 2f)), "Three are in the air.");
    }

    [Test]
    public void ABalloonGoesExactlyWhereItIsAimedEvenNearAnOpponent()
    {
        var world = World((7, 4, '1'));
        var target = new Vector2(7f, 4.9f); // near the opponent, but not on it
        world.Throw(target);
        var aimed = (target - world.Player.Position).normalized;
        Assert.That(world.Shots[0].Velocity.normalized.x, Is.EqualTo(aimed.x).Within(0.001f));
        Assert.That(world.Shots[0].Velocity.normalized.y, Is.EqualTo(aimed.y).Within(0.001f));
    }

    [Test]
    public void TheThrowButtonFollowsTheTurretNotTheOpponent()
    {
        var world = World((7, 4, '1'));
        world.Player.AimAngle = 180f; // pointing left, away from the opponent
        Assert.IsTrue(world.ThrowAhead());
        Assert.Less(world.Shots[0].Velocity.x, 0f);
        Assert.AreEqual(0f, world.Shots[0].Velocity.y, 0.001f);
        Assert.AreEqual(180f, Mathf.Abs(world.Player.AimAngle), 0.01f);
    }

    [Test]
    public void OpponentsHoldTheirFireAtTheStart()
    {
        var world = World((4, 3, '1'));
        Run(world, SplashWorld.Grace - 0.1f);
        Assert.AreEqual(0, world.Shots.Count);
        Run(world, 4f);
        Assert.IsTrue(world.PlayerWasHit || world.Shots.Count > 0, "Then it takes a shot.");
    }

    [Test]
    public void EveryStageIsPlayable()
    {
        for (int stage = 1; stage <= 80; stage++)
        {
            var layout = SplashStages.Layout(stage);
            Assert.IsTrue(SplashStages.IsPlayable(layout), "stage " + stage);
            CollectionAssert.AreEqual(layout, SplashStages.Layout(stage), "A stage never changes.");
        }
        Assert.Greater(new SplashWorld(SplashStages.Layout(40), new System.Random(1)).Enemies.Count,
            new SplashWorld(SplashStages.Layout(7), new System.Random(1)).Enemies.Count - 1);
    }

    [Test]
    public void ARoundOfBumpingAroundNeverBreaksTheRules()
    {
        var random = new System.Random(4);
        for (int stage = 1; stage <= 20; stage++)
        {
            var world = new SplashWorld(SplashStages.Layout(stage), random);
            for (int i = 0; i < 1500 && !world.PlayerWasHit && !world.IsCleared; i++)
            {
                world.MovePlayer(new Vector2((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f) * 2f, 0.02f);
                if (i % 15 == 0) world.Throw(new Vector2((float)random.NextDouble() * 10f, (float)random.NextDouble() * 12f));
                world.Step(0.02f);
                foreach (var cart in world.Enemies.Where(e => e.Alive).Append(world.Player))
                    Assert.IsFalse(world.IsWall(Mathf.FloorToInt(cart.Position.x), Mathf.FloorToInt(cart.Position.y)),
                        "A cart is inside a wall on stage " + stage);
            }
        }
    }
}
