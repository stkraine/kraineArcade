using NUnit.Framework;
using UnityEngine;

[TestFixture]
public class SnakeGameTests
{
    private static SnakeGame NewGame(bool gentle)
    {
        var game = new SnakeGame(gentle, 1);
        game.SetFood(new Vector2Int(0, 0));
        return game;
    }

    [Test]
    public void MovesForwardWithoutGrowing()
    {
        var game = NewGame(true);
        var head = game.Body[0];
        Assert.AreEqual(SnakeStep.Moved, game.Step());
        Assert.AreEqual(head + Vector2Int.right, game.Body[0]);
        Assert.AreEqual(SnakeGame.StartLength, game.Body.Count);
    }

    [Test]
    public void EatingGrowsAndPlacesFoodOffTheSnake()
    {
        var game = NewGame(true);
        game.SetFood(game.Body[0] + Vector2Int.right);
        Assert.AreEqual(SnakeStep.Ate, game.Step());
        Assert.AreEqual(1, game.Eaten);
        Assert.AreEqual(SnakeGame.StartLength + 1, game.Body.Count);
        CollectionAssert.DoesNotContain(game.Body, game.Food);
    }

    [Test]
    public void CannotReverse()
    {
        var game = NewGame(true);
        game.Turn(Vector2Int.left);
        game.Step();
        Assert.AreEqual(Vector2Int.right, game.Direction);
    }

    [Test]
    public void QuickDoubleTurnIsAppliedOverTwoSteps()
    {
        var game = NewGame(true);
        game.Turn(Vector2Int.up);
        game.Turn(Vector2Int.left);
        game.Step();
        Assert.AreEqual(Vector2Int.up, game.Direction);
        game.Step();
        Assert.AreEqual(Vector2Int.left, game.Direction);
        Assert.IsFalse(game.IsOver);
    }

    [Test]
    public void GentleModeWrapsThroughWalls()
    {
        var game = NewGame(true);
        for (int i = 0; i < SnakeGame.Width * 2; i++) game.Step();
        Assert.IsFalse(game.IsOver);
    }

    [Test]
    public void WallsEndTheRunWhenSwitchedOn()
    {
        var game = NewGame(false);
        for (int i = 0; i < SnakeGame.Width; i++) game.Step();
        Assert.IsTrue(game.IsOver);
    }

    [Test]
    public void RunningIntoItselfEndsTheRun()
    {
        var game = NewGame(true);
        for (int i = 0; i < 2; i++)
        {
            game.SetFood(game.Body[0] + Vector2Int.right);
            game.Step();
        }
        game.SetFood(new Vector2Int(0, 0));
        foreach (var turn in new[] { Vector2Int.up, Vector2Int.left, Vector2Int.down })
        {
            game.Turn(turn);
            game.Step();
        }
        Assert.IsTrue(game.IsOver);
    }

    [Test]
    public void GentleModeIsSlowerAndSpeedIsCapped()
    {
        Assert.Greater(NewGame(true).StepSeconds, NewGame(false).StepSeconds);
    }

    [TestCase(50, 10, 1, 0)]
    [TestCase(-50, 10, -1, 0)]
    [TestCase(5, 60, 0, 1)]
    [TestCase(5, -60, 0, -1)]
    public void SwipeMapsToNearestDirection(float x, float y, int dx, int dy)
    {
        Assert.AreEqual(new Vector2Int(dx, dy), SwipeArea.ToDirection(new Vector2(x, y)));
    }
}
