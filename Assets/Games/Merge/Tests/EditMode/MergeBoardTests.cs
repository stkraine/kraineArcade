using System;
using System.Linq;
using NUnit.Framework;

[TestFixture]
public class MergeBoardTests
{
    private static MergeBoard Board(params int[] cells) =>
        new MergeBoard(cells.Concat(new int[16 - cells.Length]).ToArray(), new Random(1));

    // The spawned tile is random, so compare with it taken out.
    private static int[] Cells(MergeBoard board) =>
        Enumerable.Range(0, 16).Select(i => i == board.Spawned ? 0 : board.Cell(i)).ToArray();

    [Test]
    public void StartsWithTwoTiles()
    {
        var board = new MergeBoard(new Random(5));
        Assert.AreEqual(2, Enumerable.Range(0, 16).Count(i => board.Cell(i) != 0));
        Assert.AreEqual(0, board.Score);
    }

    [Test]
    public void EqualTilesMergeOncePerPair()
    {
        var board = Board(1, 1, 1, 1);
        Assert.IsTrue(board.Move(MergeDirection.Left));
        CollectionAssert.AreEqual(new[] { 2, 2, 0, 0 }, Cells(board).Take(4));
        Assert.AreEqual(8, board.Score);
    }

    [Test]
    public void ATileThatJustMergedDoesNotMergeAgain()
    {
        var board = Board(1, 1, 2, 0);
        board.Move(MergeDirection.Left);
        CollectionAssert.AreEqual(new[] { 2, 2, 0, 0 }, Cells(board).Take(4));
    }

    [Test]
    public void TilesSlideInEveryDirection()
    {
        var right = Board(1, 0, 0, 0);
        right.Move(MergeDirection.Right);
        Assert.AreEqual(1, Cells(right)[3]);

        var down = Board(1);
        down.Move(MergeDirection.Down);
        Assert.AreEqual(1, Cells(down)[12]);

        var up = Board(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 3);
        up.Move(MergeDirection.Up);
        Assert.AreEqual(3, Cells(up)[0]);
    }

    [Test]
    public void ANoOpMoveChangesNothing()
    {
        var board = Board(1, 2, 3, 4);
        Assert.IsFalse(board.Move(MergeDirection.Left));
        Assert.AreEqual(-1, board.Spawned);
        Assert.IsFalse(board.CanUndo);
    }

    [Test]
    public void AMoveAddsOneTile()
    {
        var board = Board(1, 0, 0, 2);
        board.Move(MergeDirection.Left);
        Assert.AreEqual(3, Enumerable.Range(0, 16).Count(i => board.Cell(i) != 0));
        Assert.GreaterOrEqual(board.Spawned, 0);
    }

    [Test]
    public void UndoRestoresTheBoardAndScoreOnce()
    {
        var board = Board(1, 1);
        board.Move(MergeDirection.Left);
        board.Undo();
        Assert.AreEqual(1, board.Cell(0));
        Assert.AreEqual(1, board.Cell(1));
        Assert.AreEqual(0, board.Score);
        Assert.IsFalse(board.CanUndo);
    }

    [Test]
    public void FullBoardWithNoPairsIsOver()
    {
        var stuck = Board(1, 2, 1, 2, 2, 1, 2, 1, 1, 2, 1, 2, 2, 1, 2, 1);
        Assert.IsTrue(stuck.IsOver);
        var oneMerge = Board(1, 2, 1, 2, 2, 1, 2, 1, 1, 2, 1, 2, 2, 1, 2, 2);
        Assert.IsFalse(oneMerge.IsOver);
    }

    [Test]
    public void RandomGamesAlwaysEndWithoutBreakingTheRules()
    {
        var random = new Random(9);
        for (int game = 0; game < 20; game++)
        {
            var board = new MergeBoard(random);
            for (int move = 0; move < 5000 && !board.IsOver; move++)
            {
                int before = Enumerable.Range(0, 16).Sum(i => board.Cell(i) == 0 ? 0 : 1 << board.Cell(i));
                if (!board.Move((MergeDirection)random.Next(4))) continue;
                int after = Enumerable.Range(0, 16).Sum(i => board.Cell(i) == 0 ? 0 : 1 << board.Cell(i));
                Assert.That(after - before, Is.EqualTo(2).Or.EqualTo(4), "A move adds exactly one new tile.");
            }
            Assert.IsTrue(board.IsOver);
        }
    }
}
