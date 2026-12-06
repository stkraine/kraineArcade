using System;
using System.Linq;
using NUnit.Framework;

[TestFixture]
public class CheckersTests
{
    // Cells by (column, row).
    private static int At(int x, int y) => y * 8 + x;

    private static CheckersBoard Position(int current, params (int x, int y, int piece)[] pieces)
    {
        var cells = new int[64];
        foreach (var (x, y, piece) in pieces) cells[At(x, y)] = piece;
        return new CheckersBoard(cells, current);
    }

    [Test]
    public void OpeningHasTwelvePiecesEachAndSevenMoves()
    {
        var board = new CheckersBoard();
        Assert.AreEqual(12, board.Count(1));
        Assert.AreEqual(12, board.Count(2));
        Assert.AreEqual(7, board.Steps().Count);
        Assert.IsTrue(board.Steps().All(s => !s.IsJump));
    }

    [Test]
    public void ManMovesForwardOnly()
    {
        var board = Position(1, (3, 4, 1), (0, 0, 2));
        CollectionAssert.AreEquivalent(new[] { At(2, 3), At(4, 3) }, board.Steps().Select(s => s.To).ToArray());
    }

    [Test]
    public void JumpsAreCompulsory()
    {
        var board = Position(1, (3, 4, 1), (4, 3, 2), (0, 7, 1));
        var steps = board.Steps();
        Assert.AreEqual(1, steps.Count);
        Assert.IsTrue(steps[0].IsJump);
        Assert.IsFalse(board.Play(At(0, 7), At(1, 6)), "A slide is not allowed when a jump is available.");
        Assert.IsTrue(board.Play(At(3, 4), At(5, 2)));
        Assert.AreEqual(0, board.Cell(At(4, 3)));
    }

    [Test]
    public void ARunOfJumpsMustBeFinishedByTheSamePiece()
    {
        var board = Position(1, (1, 6, 1), (2, 5, 2), (4, 3, 2), (6, 7, 1), (0, 0, 2));
        Assert.IsTrue(board.Play(At(1, 6), At(3, 4)));
        Assert.AreEqual(1, board.Current, "Still player 1's turn.");
        Assert.AreEqual(At(3, 4), board.ChainFrom);
        var steps = board.Steps();
        Assert.AreEqual(1, steps.Count);
        Assert.AreEqual(At(3, 4), steps[0].From);
        board.Play(steps[0]);
        Assert.AreEqual(2, board.Current);
        Assert.AreEqual(-1, board.ChainFrom);
        Assert.AreEqual(1, board.Count(2), "Both captured pieces are gone.");
    }

    [Test]
    public void ReachingTheFarRowCrownsAndEndsTheTurn()
    {
        // The crowned piece could jump back, but a newly crowned piece stops.
        var board = Position(1, (2, 2, 1), (3, 1, 2), (5, 7, 1));
        board.Play(At(2, 2), At(4, 0));
        Assert.AreEqual(3, board.Cell(At(4, 0)));
        Assert.AreEqual(2, board.Current);
    }

    [Test]
    public void KingsMoveBothWays()
    {
        var board = Position(1, (3, 4, 3), (7, 0, 2));
        CollectionAssert.AreEquivalent(
            new[] { At(2, 3), At(4, 3), At(2, 5), At(4, 5) }, board.Steps().Select(s => s.To).ToArray());
    }

    [Test]
    public void ThePlayerWhoCannotMoveLoses()
    {
        var board = Position(1, (2, 3, 1), (1, 2, 2), (3, 2, 2), (0, 1, 2), (4, 1, 2), (2, 1, 2));
        // Player 1's only piece is boxed in by pieces that cannot be jumped.
        Assert.IsTrue(board.IsOver);
        Assert.AreEqual(2, board.Winner);
    }

    [Test]
    public void CapturingTheLastPieceWins()
    {
        var board = Position(1, (3, 4, 1), (4, 3, 2));
        board.Play(At(3, 4), At(5, 2));
        Assert.IsTrue(board.IsOver);
        Assert.AreEqual(1, board.Winner);
    }

    [Test]
    public void SmartTakesAFreePieceAndOpponentsAlwaysPlayLegally()
    {
        var board = Position(2, (3, 3, 2), (4, 4, 1), (1, 7, 1), (6, 0, 2));
        var step = CheckersOpponent.Choose(board, true, new Random(1));
        Assert.IsTrue(step.IsJump);

        var random = new Random(11);
        int smartWins = 0;
        for (int game = 0; game < 4; game++)
        {
            int smartPlayer = 1 + game % 2;
            var play = new CheckersBoard();
            for (int ply = 0; ply < 400 && !play.IsOver; ply++)
                Assert.IsTrue(play.Play(CheckersOpponent.Choose(play, play.Current == smartPlayer, random)));
            if (play.Winner == smartPlayer) smartWins++;
        }
        Assert.GreaterOrEqual(smartWins, 3);
    }
}
