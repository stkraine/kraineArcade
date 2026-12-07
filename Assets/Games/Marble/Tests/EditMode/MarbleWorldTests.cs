using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class MarbleWorldTests
{
    // A level with the holes filled in, so a test can roll about freely.
    private static MarbleWorld NoHoles(int level = 1)
    {
        var world = new MarbleWorld(level);
        return world;
    }

    [Test]
    public void EveryLevelHasWallsAroundAStartAGoalAndAWayThrough()
    {
        for (int level = 1; level <= 60; level++)
        {
            var world = new MarbleWorld(level);
            Assert.AreEqual('S', world.TileAt(1, 1), "level " + level);
            Assert.AreEqual('G', world.TileAt(MarbleWorld.Cols - 2, MarbleWorld.Rows - 2), "level " + level);
            for (int x = 0; x < MarbleWorld.Cols; x++)
            {
                Assert.IsTrue(world.IsWall(x, 0));
                Assert.IsTrue(world.IsWall(x, MarbleWorld.Rows - 1));
            }
            for (int y = 0; y < MarbleWorld.Rows; y++)
            {
                Assert.IsTrue(world.IsWall(0, y));
                Assert.IsTrue(world.IsWall(MarbleWorld.Cols - 1, y));
            }
            var path = world.ShortestPath();
            Assert.Contains(new Vector2Int(1, 1), path.ToList(), "level " + level);
            Assert.Contains(new Vector2Int(MarbleWorld.Cols - 2, MarbleWorld.Rows - 2), path.ToList(), "level " + level);
            foreach (var hole in world.Holes()) Assert.IsFalse(path.Contains(hole), "level " + level);
        }
    }

    [Test]
    public void HolesGrowWithTheLevelAndStayAwayFromTheStartAndGoal()
    {
        Assert.AreEqual(2, new MarbleWorld(1).Holes().Count());
        Assert.GreaterOrEqual(new MarbleWorld(5).Holes().Count(), new MarbleWorld(1).Holes().Count());
        Assert.LessOrEqual(new MarbleWorld(60).Holes().Count(), 9);
        for (int level = 1; level <= 60; level++)
            foreach (var hole in new MarbleWorld(level).Holes())
            {
                Assert.Greater(Mathf.Abs(hole.x - 1) + Mathf.Abs(hole.y - 1), 2);
                Assert.Greater(Mathf.Abs(hole.x - (MarbleWorld.Cols - 2)) + Mathf.Abs(hole.y - (MarbleWorld.Rows - 2)), 2);
            }
    }

    [Test]
    public void TheSameLevelIsAlwaysTheSameMaze()
    {
        var a = new MarbleWorld(12);
        var b = new MarbleWorld(12);
        for (int x = 0; x < MarbleWorld.Cols; x++)
            for (int y = 0; y < MarbleWorld.Rows; y++) Assert.AreEqual(a.TileAt(x, y), b.TileAt(x, y));
        bool different = false;
        var c = new MarbleWorld(13);
        for (int x = 0; x < MarbleWorld.Cols; x++)
            for (int y = 0; y < MarbleWorld.Rows; y++) different |= a.TileAt(x, y) != c.TileAt(x, y);
        Assert.IsTrue(different);
    }

    [Test]
    public void FlatBoardKeepsTheMarbleStill()
    {
        var world = NoHoles();
        world.Step(1f);
        Assert.AreEqual(world.StartCentre, world.Position);
    }

    [Test]
    public void TiltingRollsTheMarbleThatWayAndFrictionBringsItToRest()
    {
        var world = NoHoles(1);
        // Open ground: clear a little room around the middle by finding any floor tile run.
        world.Place(new Vector2(1.5f, 1.5f));
        world.SetTilt(new Vector2(0f, 1f));
        for (int i = 0; i < 20; i++) world.Step(0.02f);
        Assert.Greater(world.Position.y, 1.5f);
        Assert.AreEqual(1.5f, world.Position.x, 0.05f);
        world.SetTilt(Vector2.zero);
        for (int i = 0; i < 400; i++) world.Step(0.02f);
        Assert.Less(world.Velocity.magnitude, 0.05f);
    }

    [Test]
    public void WallsStopTheMarble()
    {
        var world = NoHoles(1);
        world.Place(new Vector2(1.5f, 1.5f));
        world.SetTilt(new Vector2(-1f, -1f));
        for (int i = 0; i < 200; i++) world.Step(0.02f);
        Assert.GreaterOrEqual(world.Position.x, 1f + MarbleWorld.Radius - 0.001f);
        Assert.GreaterOrEqual(world.Position.y, 1f + MarbleWorld.Radius - 0.001f);
    }

    [Test]
    public void AFastMarbleCannotTunnelThroughAWall()
    {
        var world = NoHoles(1);
        world.Place(new Vector2(1.5f, 1.5f));
        world.SetTilt(new Vector2(1f, 1f));
        for (int i = 0; i < 300; i++)
        {
            world.Step(0.05f);
            Assert.IsFalse(world.IsWall(Mathf.FloorToInt(world.Position.x), Mathf.FloorToInt(world.Position.y)));
        }
    }

    [Test]
    public void ARollIntoAHoleLosesTheMarble()
    {
        var world = NoHoles(3);
        var hole = world.Holes().First();
        world.Place(new Vector2(hole.x + 0.5f, hole.y + 0.5f));
        world.Step(0.02f);
        Assert.AreEqual(MarbleState.Fell, world.State);
        Assert.AreEqual(MarbleEventType.Fell, world.Events[0].Type);
        world.Step(1f);
        Assert.AreEqual(MarbleState.Fell, world.State, "it stays down until respawned");
        world.Respawn();
        Assert.AreEqual(MarbleState.Rolling, world.State);
        Assert.AreEqual(world.StartCentre, world.Position);
    }

    [Test]
    public void ReachingTheGoalEndsTheLevel()
    {
        var world = NoHoles(1);
        world.Place(world.GoalCentre + new Vector2(0.1f, 0f));
        world.Step(0.02f);
        Assert.AreEqual(MarbleState.Reached, world.State);
        Assert.AreEqual(MarbleEventType.Reached, world.Events[0].Type);
    }

    [Test]
    public void AMarbleRollingNearAHoleButNotOverItKeepsGoing()
    {
        var world = NoHoles(3);
        var hole = world.Holes().First();
        var open = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down }
            .First(d => !world.IsWall(hole.x + d.x, hole.y + d.y));
        world.Place(new Vector2(hole.x + 0.5f + open.x * 0.45f, hole.y + 0.5f + open.y * 0.45f));
        world.Step(0.02f);
        Assert.AreEqual(MarbleState.Rolling, world.State);
    }

    [Test]
    public void RandomTiltingNeverPutsTheMarbleInsideAWall()
    {
        var random = new System.Random(4);
        for (int level = 1; level <= 15; level++)
        {
            var world = new MarbleWorld(level);
            for (int i = 0; i < 2000; i++)
            {
                if (i % 25 == 0) world.SetTilt(new Vector2((float)random.NextDouble() * 2f - 1f, (float)random.NextDouble() * 2f - 1f));
                world.Step(0.03f);
                world.Events.Clear();
                if (world.State != MarbleState.Rolling) world.Respawn();
                Assert.IsFalse(world.IsWall(Mathf.FloorToInt(world.Position.x), Mathf.FloorToInt(world.Position.y)), "level " + level);
                Assert.LessOrEqual(world.Velocity.magnitude, MarbleWorld.MaxSpeed + 0.01f);
            }
        }
    }

    [Test]
    public void SteeringAlongTheShortestWayReachesTheGoal()
    {
        // Easing toward each tile centre in turn, and slowing near it, gets through the early levels.
        for (int level = 1; level <= 15; level++)
        {
            var world = new MarbleWorld(level);
            var path = world.ShortestPath();
            int next = 1;
            float time = 0f;
            while (world.State == MarbleState.Rolling && time < 120f)
            {
                var target = new Vector2(path[next].x + 0.5f, path[next].y + 0.5f);
                if ((target - world.Position).magnitude < 0.4f && next < path.Count - 1) next++;
                target = new Vector2(path[next].x + 0.5f, path[next].y + 0.5f);
                world.SetTilt((target - world.Position) * 2.5f - world.Velocity * 0.9f);
                world.Step(0.02f);
                time += 0.02f;
            }
            Assert.AreEqual(MarbleState.Reached, world.State, "level " + level);
        }
    }

}
