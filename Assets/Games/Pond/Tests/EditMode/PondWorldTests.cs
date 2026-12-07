using NUnit.Framework;
using UnityEngine;

public class PondWorldTests
{
    private static PondWorld World(int level = 1, int seed = 1) => new PondWorld(level, new System.Random(seed));

    // A world with the traffic cleared away, so a test places exactly what it needs.
    private static PondWorld Empty()
    {
        var world = World();
        foreach (var lane in world.Lanes) lane.Items.Clear();
        return world;
    }

    [Test]
    public void StartsAtTheBottomMiddleWithRoadAndRiver()
    {
        var world = World();
        Assert.AreEqual(PondWorld.StartRow, world.FrogRow);
        Assert.AreEqual(4f, world.FrogX);
        Assert.IsTrue(world.FrogAlive);
        Assert.AreEqual(8, world.Lanes.Count);
        Assert.AreEqual(PondTerrain.Road, world.LaneAt(8).Terrain);
        Assert.AreEqual(PondTerrain.Water, world.LaneAt(2).Terrain);
        Assert.IsNull(world.LaneAt(5));
    }

    [Test]
    public void HopsMoveOneCellAndStayOnTheBoard()
    {
        var world = Empty();
        Assert.IsTrue(world.Hop(0, -1));
        Assert.AreEqual(9, world.FrogRow);
        Assert.IsFalse(world.Hop(0, 1) && world.Hop(0, 1), "cannot hop below the start");
        world.PlaceFrog(0, 10);
        Assert.IsFalse(world.Hop(-1, 0));
        world.PlaceFrog(PondWorld.Cols - 1, 10);
        Assert.IsFalse(world.Hop(1, 0));
        world.PlaceFrog(3, 10);
        Assert.IsTrue(world.Hop(1, 0));
        Assert.AreEqual(4f, world.FrogX);
    }

    [Test]
    public void ACarCrushesTheFrog()
    {
        var world = Empty();
        world.PlaceFrog(4, 8);
        world.AddItem(8, 3.5f);
        world.Step(0.01f);
        Assert.IsFalse(world.FrogAlive);
        Assert.AreEqual(PondEventType.Crashed, world.Events[0].Type);
    }

    [Test]
    public void ACarNextDoorDoesNothing()
    {
        var world = Empty();
        world.PlaceFrog(4, 8);
        world.AddItem(7, 4f);
        world.AddItem(8, 0f);
        world.Step(0.01f);
        Assert.IsTrue(world.FrogAlive);
    }

    [Test]
    public void AFastCarCannotJumpOverTheFrog()
    {
        var world = Empty();
        var lane = world.LaneAt(8);
        lane.Speed = 4.2f;
        world.PlaceFrog(4, 8);
        world.AddItem(8, 1.5f);
        for (int i = 0; i < 20 && world.FrogAlive; i++) world.Step(0.05f);
        Assert.IsFalse(world.FrogAlive);
    }

    [Test]
    public void WaterDrownsAFrogWithoutALog()
    {
        var world = Empty();
        world.PlaceFrog(4, 5);
        Assert.IsTrue(world.Hop(0, -1));
        Assert.IsFalse(world.FrogAlive);
        Assert.AreEqual(PondEventType.Splashed, world.Events[world.Events.Count - 1].Type);
    }

    [Test]
    public void ALogHoldsAndCarriesTheFrog()
    {
        var world = Empty();
        var lane = world.LaneAt(4);
        lane.Speed = 1f;
        world.AddItem(4, 3f); // covers x 3..6
        world.PlaceFrog(4, 5);
        Assert.IsTrue(world.Hop(0, -1));
        Assert.IsTrue(world.FrogAlive);
        world.Step(1f);
        Assert.AreEqual(5f, world.FrogX, 0.01f);
        Assert.IsTrue(world.FrogAlive);
    }

    [Test]
    public void ALogCarriesTheFrogOffTheBoard()
    {
        var world = Empty();
        var lane = world.LaneAt(4);
        lane.Speed = 2f;
        world.AddItem(4, 5f);
        world.PlaceFrog(7, 4);
        for (int i = 0; i < 40 && world.FrogAlive; i++) world.Step(0.05f);
        Assert.IsFalse(world.FrogAlive);
    }

    [Test]
    public void ReachingTheFarBankScores()
    {
        var world = Empty();
        world.PlaceFrog(4, 1);
        world.AddItem(1, 3f);
        Assert.IsTrue(world.Hop(0, -1));
        Assert.IsTrue(world.IsReached);
        Assert.AreEqual(PondEventType.Reached, world.Events[world.Events.Count - 1].Type);
        Assert.IsFalse(world.Hop(0, 1), "no more hopping once across");
    }

    [Test]
    public void RespawnPutsTheFrogBack()
    {
        var world = Empty();
        world.PlaceFrog(4, 3);
        world.Step(0.01f);
        Assert.IsFalse(world.FrogAlive);
        world.Respawn();
        Assert.IsTrue(world.FrogAlive);
        Assert.AreEqual(PondWorld.StartRow, world.FrogRow);
    }

    [Test]
    public void TrafficIsTheSameForTheSameSeed()
    {
        var a = World(5, 9);
        var b = World(5, 9);
        for (int i = 0; i < a.Lanes.Count; i++)
        {
            Assert.AreEqual(a.Lanes[i].Speed, b.Lanes[i].Speed);
            CollectionAssert.AreEqual(a.Lanes[i].Items, b.Lanes[i].Items);
        }
    }

    [Test]
    public void EveryLevelStaysFairAndKeepsItsTrafficApart()
    {
        for (int level = 1; level <= 60; level++)
            for (int seed = 0; seed < 5; seed++)
            {
                var world = World(level, seed);
                foreach (var lane in world.Lanes)
                {
                    Assert.LessOrEqual(Mathf.Abs(lane.Speed), lane.Terrain == PondTerrain.Road ? 4.21f : 2.61f);
                    Assert.GreaterOrEqual(lane.Items.Count, 1);
                    float spacing = lane.Period / lane.Items.Count;
                    float gap = spacing - lane.Length;
                    if (lane.Terrain == PondTerrain.Road)
                        Assert.GreaterOrEqual(gap, 1.85f, "level " + level + " row " + lane.Row);
                    else
                        Assert.LessOrEqual(gap, 3.2f, "level " + level + " row " + lane.Row);
                }
            }
    }

    [Test]
    public void RandomHoppingNeverBreaksTheRules()
    {
        var random = new System.Random(3);
        for (int level = 1; level <= 12; level++)
        {
            var world = World(level, level);
            for (int i = 0; i < 1500; i++)
            {
                if (random.Next(4) == 0) world.Hop(random.Next(3) - 1, random.Next(3) - 1);
                world.Step(0.03f);
                world.Events.Clear();
                if (!world.FrogAlive || world.IsReached) world.Respawn();
                Assert.GreaterOrEqual(world.FrogRow, 0);
                Assert.LessOrEqual(world.FrogRow, PondWorld.StartRow);
                Assert.GreaterOrEqual(world.FrogX, -0.5f);
                Assert.LessOrEqual(world.FrogX, PondWorld.Cols);
                foreach (var lane in world.Lanes)
                    foreach (float x in lane.Items)
                    {
                        Assert.GreaterOrEqual(x, -(lane.Length + 1f) - 0.001f);
                        Assert.LessOrEqual(x, PondWorld.Cols + 1f + 0.001f);
                    }
            }
        }
    }
}
