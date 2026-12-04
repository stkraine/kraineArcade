using System;
using System.Linq;
using NUnit.Framework;

public class FourTests
{
    private static FourBoard Played(params int[] columns)
    {
        var board = new FourBoard();
        foreach (int column in columns) Assert.IsTrue(board.Drop(column));
        return board;
    }

    [TestCase(new[] { 0, 0, 1, 1, 2, 2, 3 }, TestName = "Across")]
    [TestCase(new[] { 0, 1, 0, 1, 0, 1, 0 }, TestName = "Up")]
    [TestCase(new[] { 0, 1, 1, 2, 2, 3, 2, 3, 3, 6, 3 }, TestName = "Rising")]
    [TestCase(new[] { 6, 5, 5, 4, 4, 3, 4, 3, 3, 0, 3 }, TestName = "Falling")]
    public void FourInALineWins(int[] columns)
    {
        var board = Played(columns);
        Assert.AreEqual(1, board.Winner);
        Assert.AreEqual(4, board.WinningLine.Count);
        Assert.IsFalse(board.CanDrop(2), "No more discs after a win.");
    }

    [Test]
    public void FullColumnsAreRefused()
    {
        var board = Played(0, 0, 0, 0, 0, 0);
        Assert.IsFalse(board.Drop(0));
        Assert.AreEqual(6, board.MoveCount);
    }

    [Test]
    public void UndoRestoresTheGame()
    {
        var board = Played(0, 1, 0, 1, 0, 1, 0);
        board.Undo();
        Assert.AreEqual(0, board.Winner);
        Assert.AreEqual(1, board.Current);
        Assert.AreEqual(0, board.Cell(0, 3));
        Assert.IsEmpty(board.WinningLine);
    }

    [Test]
    public void ComputerTakesAWin([Values] bool smart)
    {
        // Player 2 has three stacked in column 1 and it is their turn.
        var board = Played(0, 1, 0, 1, 3, 1, 5);
        Assert.AreEqual(1, FourOpponent.Choose(board, smart, new Random(1)));
        Assert.AreEqual(7, board.MoveCount, "Thinking must not change the board.");
    }

    [Test]
    public void SmartComputerBlocks([Range(1, 5)] int seed)
    {
        var board = Played(0, 6, 0, 6, 0);
        Assert.AreEqual(0, FourOpponent.Choose(board, true, new Random(seed)));
    }

    [Test]
    public void SmartUsuallyBeatsEasy()
    {
        var random = new Random(7);
        int wins = Enumerable.Range(0, 10).Count(game =>
        {
            var board = new FourBoard();
            // Alternate who starts.
            int smartPlayer = 1 + game % 2;
            while (!board.IsOver)
                board.Drop(FourOpponent.Choose(board, board.Current == smartPlayer, random));
            return board.Winner == smartPlayer;
        });
        Assert.GreaterOrEqual(wins, 8);
    }
}
