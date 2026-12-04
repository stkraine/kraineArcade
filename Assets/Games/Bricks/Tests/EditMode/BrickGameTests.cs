using NUnit.Framework;
using UnityEngine;

[TestFixture]
public class BrickGameTests
{
    [Test]
    public void BallRidesThePaddleUntilLaunched()
    {
        var game = new BrickGame();
        game.MovePaddle(30f);
        Assert.AreEqual(30f, game.Ball.x);
        game.Step(1f);
        Assert.IsTrue(game.IsHeld);
        game.Launch();
        Assert.IsFalse(game.IsHeld);
        Assert.Greater(game.Velocity.y, 0f);
    }

    [Test]
    public void PaddleStaysInsideTheField()
    {
        var game = new BrickGame();
        game.MovePaddle(-50f);
        Assert.AreEqual(game.PaddleWidth / 2f, game.PaddleX);
        game.MovePaddle(500f);
        Assert.AreEqual(BrickGame.Width - game.PaddleWidth / 2f, game.PaddleX);
    }

    [Test]
    public void PaddleSendsTheBallTowardsTheSideItHit()
    {
        var game = new BrickGame();
        game.SetBall(new Vector2(game.PaddleX - 10f, 13f), new Vector2(0f, -50f));
        Assert.AreEqual(BrickEvent.Paddle, game.Step(0.05f));
        Assert.Less(game.Velocity.x, 0f);
        Assert.Greater(game.Velocity.y, 0f);
    }

    [Test]
    public void HittingABrickFromBelowBreaksItAndBouncesDown()
    {
        var game = new BrickGame();
        var rect = BrickGame.BrickRect(2, 3);
        game.SetBall(new Vector2(rect.center.x, rect.yMin - 3f), new Vector2(0f, 50f));
        Assert.AreEqual(BrickEvent.Brick, game.Step(0.05f));
        Assert.IsFalse(game.Bricks[2, 3]);
        Assert.AreEqual(1, game.Score);
        Assert.Less(game.Velocity.y, 0f);
    }

    [Test]
    public void AFastBallDoesNotPassThroughBricks()
    {
        var game = new BrickGame();
        game.SetBall(new Vector2(BrickGame.BrickRect(0, 3).center.x, 70f), new Vector2(0f, 600f));
        game.Step(0.1f);
        Assert.IsFalse(game.Bricks[0, 3]);
        Assert.IsTrue(game.Bricks[0, 2]);
    }

    [Test]
    public void LosingEveryBallEndsTheGame()
    {
        var game = new BrickGame();
        for (int lost = 1; lost <= BrickGame.StartLives; lost++)
        {
            game.SetBall(new Vector2(90f, 4f), new Vector2(0f, -50f));
            game.MovePaddle(0f);
            var expected = lost < BrickGame.StartLives ? BrickEvent.LostBall : BrickEvent.GameOver;
            Assert.AreEqual(expected, game.Step(0.2f));
        }
        Assert.IsTrue(game.IsOver);
        game.Launch();
        Assert.IsTrue(game.IsHeld);
    }

    [Test]
    public void ClearingEveryBrickStartsTheNextLevel()
    {
        var game = new BrickGame();
        float speed = game.Speed;
        Assert.AreEqual(BrickEvent.LevelCleared, ClearLevel(game));
        Assert.AreEqual(2, game.Level);
        Assert.IsTrue(game.IsHeld);
        Assert.Greater(game.Remaining, 0);
        Assert.Greater(game.Speed, speed);
    }

    [Test]
    public void EveryPatternCanBeClearedAndSpeedIsCapped()
    {
        var game = new BrickGame();
        for (int level = 1; level <= 12; level++)
        {
            Assert.Greater(game.Remaining, 0, "level " + level);
            Assert.AreEqual(BrickEvent.LevelCleared, ClearLevel(game), "level " + level);
        }
        Assert.LessOrEqual(game.Speed, 85f);
    }

    // Breaks each brick by sending the ball up into it from just underneath.
    private static BrickEvent ClearLevel(BrickGame game)
    {
        int level = game.Level;
        var last = BrickEvent.None;
        // Bottom rows first, so nothing is in the way.
        for (int r = BrickGame.Rows - 1; r >= 0; r--)
            for (int c = 0; c < BrickGame.Columns; c++)
            {
                if (game.Level != level || !game.Bricks[c, r]) continue;
                var rect = BrickGame.BrickRect(c, r);
                game.SetBall(new Vector2(rect.center.x, rect.yMin - BrickGame.BallRadius - 0.1f),
                    new Vector2(0f, 20f));
                last = game.Step(0.02f);
            }
        return last;
    }
}
