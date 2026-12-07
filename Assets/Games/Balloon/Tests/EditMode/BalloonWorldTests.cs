using NUnit.Framework;
using UnityEngine;

public class BalloonWorldTests
{
    private static BalloonWorld World(int seed = 1) => new BalloonWorld(new System.Random(seed));

    private static BalloonWorld Quiet()
    {
        var world = World();
        world.Clear();
        return world;
    }

    [Test]
    public void StartsInTheMiddleOnTheGroundWithThreeLives()
    {
        var world = World();
        Assert.AreEqual(BalloonWorld.Width / 2f, world.X);
        Assert.AreEqual(0f, world.Height);
        Assert.AreEqual(3, world.Lives);
        Assert.IsFalse(world.IsOver);
    }

    [Test]
    public void RisesByItselfAndGetsFasterButNotForever()
    {
        var world = Quiet();
        world.Step(1f);
        Assert.AreEqual(2f, world.Height, 0.05f);
        for (int i = 0; i < 4000; i++) { world.Clear(); world.Step(0.05f); if (world.IsOver) break; }
        Assert.AreEqual(4f, world.Climb, 0.001f);
    }

    [Test]
    public void TiltSteersAndEasesIn()
    {
        var world = Quiet();
        world.SetTilt(1f);
        world.Step(0.1f);
        float soon = world.X - 5f;
        Assert.Greater(soon, 0f);
        Assert.Less(world.SideVelocity, BalloonWorld.MaxSideSpeed, "it does not jump to full speed");
        world.SetTilt(-1f);
        for (int i = 0; i < 40; i++) world.Step(0.05f);
        Assert.Less(world.X, 5f);
    }

    [Test]
    public void TheSidesOfTheSkyHoldTheBalloon()
    {
        var world = Quiet();
        world.SetTilt(1f);
        for (int i = 0; i < 100; i++) { world.Clear(); world.Step(0.05f); }
        Assert.AreEqual(BalloonWorld.Width - BalloonWorld.BalloonRadius, world.X, 0.001f);
        world.SetTilt(-1f);
        for (int i = 0; i < 100; i++) { world.Clear(); world.Step(0.05f); }
        Assert.AreEqual(BalloonWorld.BalloonRadius, world.X, 0.001f);
    }

    [Test]
    public void TiltIsClamped()
    {
        var world = Quiet();
        world.SetTilt(50f);
        for (int i = 0; i < 20; i++) world.Step(0.05f);
        Assert.LessOrEqual(world.SideVelocity, BalloonWorld.MaxSideSpeed + 0.001f);
    }

    [Test]
    public void ABirdCostsALifeAndThenTheBalloonIsSafeForAMoment()
    {
        var world = Quiet();
        world.AddBird(new Vector2(5f, 0.5f), 0f);
        world.Step(0.1f);
        Assert.AreEqual(2, world.Lives);
        Assert.Greater(world.Safe, 1f);
        Assert.AreEqual(BalloonEventType.Hit, world.Events[0].Type);
        // Another bird right away does nothing.
        world.AddBird(new Vector2(5f, world.Height + 0.2f), 0f);
        world.Step(0.1f);
        Assert.AreEqual(2, world.Lives);
        // Once the safe time is over, birds count again.
        for (int i = 0; i < 40; i++) { world.Clear(); world.Step(0.05f); }
        Assert.AreEqual(0f, world.Safe);
        world.AddBird(new Vector2(world.X, world.Height + 0.1f), 0f);
        world.Step(0.05f);
        Assert.AreEqual(1, world.Lives);
    }

    [Test]
    public void ThreeBonksEndTheFlight()
    {
        var world = Quiet();
        for (int i = 0; i < 3; i++)
        {
            world.AddBird(new Vector2(world.X, world.Height + 0.2f), 0f);
            world.Step(0.05f);
            for (int k = 0; k < 40 && !world.IsOver; k++) { world.Clear(); world.Step(0.05f); }
        }
        Assert.IsTrue(world.IsOver);
        Assert.AreEqual(BalloonEventType.Over, world.Events[world.Events.Count - 1].Type);
        float height = world.Height;
        world.Step(1f);
        Assert.AreEqual(height, world.Height, "nothing moves once it is over");
    }

    [Test]
    public void StarsScoreTen()
    {
        var world = Quiet();
        world.AddStar(new Vector2(5f, 0.3f));
        world.Step(0.1f);
        Assert.AreEqual(1, world.Stars);
        Assert.AreEqual(world.Metres + 10, world.Score);
        Assert.AreEqual(BalloonEventType.StarCollected, world.Events[0].Type);
        Assert.AreEqual(0, world.StarList.Count);
    }

    [Test]
    public void ABirdFarAwayDoesNothing()
    {
        var world = Quiet();
        world.AddBird(new Vector2(0f, 0.3f), 0f);
        world.Step(0.2f);
        Assert.AreEqual(3, world.Lives);
    }

    [Test]
    public void ABirdCannotSkipPastInOneLongFrame()
    {
        var world = Quiet();
        world.AddBird(new Vector2(6.9f, 1f), -3.8f); // crosses the balloon half a second in
        world.SetTilt(0f);
        world.Step(1.0f); // one long frame
        Assert.AreEqual(2, world.Lives);
    }

    [Test]
    public void SkyIsFilledAheadAndTidiedBehind()
    {
        var world = World();
        Assert.Greater(world.Birds.Count + world.StarList.Count, 0);
        for (int i = 0; i < 400; i++) { world.Step(0.05f); if (world.IsOver) { world.Clear(); } }
        foreach (var bird in world.Birds) Assert.GreaterOrEqual(bird.Position.y, world.Height - 6.01f);
        foreach (var star in world.StarList) Assert.GreaterOrEqual(star.Position.y, world.Height - 6.01f);
    }

    [Test]
    public void SameSeedMakesTheSameSky()
    {
        var a = World(7);
        var b = World(7);
        Assert.AreEqual(a.Birds.Count, b.Birds.Count);
        for (int i = 0; i < a.Birds.Count; i++) Assert.AreEqual(a.Birds[i].Position, b.Birds[i].Position);
        for (int i = 0; i < a.StarList.Count; i++) Assert.AreEqual(a.StarList[i].Position, b.StarList[i].Position);
    }

    [Test]
    public void BirdRowsStayApartSoThereIsAlwaysRoomToDodge()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var world = World(seed);
            world.Clear();
            // Re-generate far up so the rows are those of a high climb.
            var high = World(seed);
            for (int i = 0; i < 3000; i++) { high.Clear(); high.Step(0.05f); }
            for (int i = 0; i < 400 && !high.IsOver; i++) high.Step(0.05f);
            var birds = high.Birds;
            for (int i = 0; i < birds.Count; i++)
                for (int k = i + 1; k < birds.Count; k++)
                    Assert.GreaterOrEqual(Mathf.Abs(birds[i].Position.y - birds[k].Position.y), 3.3f, "seed " + seed);
            foreach (var bird in birds) Assert.LessOrEqual(Mathf.Abs(bird.Speed), 3.81f);
        }
    }

    [Test]
    public void RandomSteeringNeverBreaksTheRules()
    {
        var random = new System.Random(5);
        for (int seed = 0; seed < 10; seed++)
        {
            var world = World(seed);
            for (int i = 0; i < 3000 && !world.IsOver; i++)
            {
                if (i % 20 == 0) world.SetTilt((float)random.NextDouble() * 2f - 1f);
                world.Step(0.033f);
                world.Events.Clear();
                Assert.GreaterOrEqual(world.X, BalloonWorld.BalloonRadius - 0.001f);
                Assert.LessOrEqual(world.X, BalloonWorld.Width - BalloonWorld.BalloonRadius + 0.001f);
                Assert.GreaterOrEqual(world.Lives, 0);
                Assert.GreaterOrEqual(world.Height, 0f);
            }
        }
    }
}
