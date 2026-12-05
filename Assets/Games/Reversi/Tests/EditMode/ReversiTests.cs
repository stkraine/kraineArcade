using System;
using System.Linq;
using NUnit.Framework;

[TestFixture]
public class ReversiTests
{
    [Test]
    public void OpeningHasTwoDiscsEachAndFourMoves()
    {
        var board = new ReversiBoard();
        Assert.AreEqual(2, board.Count(1));
        Assert.AreEqual(2, board.Count(2));
        CollectionAssert.AreEquivalent(new[] { 19, 26, 37, 44 }, board.Moves().ToArray());
    }

    [Test]
    public void PlayingTurnsOverTheTrappedDisc()
    {
        var board = new ReversiBoard();
        Assert.IsTrue(board.Play(19));
        Assert.AreEqual(1, board.Cell(27));
        Assert.AreEqual(4, board.Count(1));
        Assert.AreEqual(1, board.Count(2));
        Assert.AreEqual(2, board.Current);
    }

    [Test]
    public void AMoveMustTurnSomethingOver()
    {
        var board = new ReversiBoard();
        Assert.IsFalse(board.Play(0));
        Assert.IsFalse(board.Play(27));
        Assert.AreEqual(1, board.Current);
    }

    [Test]
    public void LinesDoNotWrapAroundTheEdge()
    {
        var cells = new int[64];
        cells[7] = 2;  // end of the first row
        cells[8] = 1;  // start of the second
        var board = new ReversiBoard(cells, 1);
        Assert.IsEmpty(board.Flips(6));
    }

    [Test]
    public void APlayerWithNoMoveIsPassedOver()
    {
        var cells = new int[64];
        cells[0] = 1; cells[1] = 2;
        cells[16] = 1; cells[17] = 2;
        var board = new ReversiBoard(cells, 1);
        board.Play(2);
        Assert.IsTrue(board.Passed);
        Assert.IsFalse(board.IsOver);
        Assert.AreEqual(1, board.Current);
    }

    [Test]
    public void TheGameEndsWhenNeitherCanMove()
    {
        var cells = new int[64];
        cells[0] = 1; cells[1] = 2;
        var board = new ReversiBoard(cells, 1);
        board.Play(2);
        Assert.IsTrue(board.IsOver);
        Assert.AreEqual(1, board.Winner);
    }

    [Test]
    public void SmartTakesACorner()
    {
        var cells = new int[64];
        cells[1] = 2; cells[2] = 1;
        cells[27] = 2; cells[28] = 1;
        cells[35] = 1; cells[36] = 2;
        var board = new ReversiBoard(cells, 1);
        Assert.AreEqual(0, ReversiOpponent.Choose(board, true, new Random(1)));
    }

    [Test]
    public void BothOpponentsFinishGamesWithLegalMovesAndSmartUsuallyWins()
    {
        var random = new Random(7);
        int smartWins = 0;
        for (int game = 0; game < 6; game++)
        {
            int smartPlayer = 1 + game % 2;
            var board = new ReversiBoard();
            while (!board.IsOver)
                Assert.IsTrue(board.Play(ReversiOpponent.Choose(board, board.Current == smartPlayer, random)));
            if (board.Winner == smartPlayer) smartWins++;
        }
        Assert.GreaterOrEqual(smartWins, 5);
    }
}
