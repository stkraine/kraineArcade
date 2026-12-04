using System.Linq;
using NUnit.Framework;

public class SlideTests
{
    private static int[] Tiles(SlideBoard board) => Enumerable.Range(0, board.Size * board.Size).Select(board.Tile).ToArray();

    [Test]
    public void ShufflesAreSolvableAndNotSolved([Values(3, 4, 5)] int size, [Range(1, 10)] int seed)
    {
        var board = SlideBoard.Shuffled(size, seed);
        var tiles = Tiles(board);
        CollectionAssert.AreEquivalent(Enumerable.Range(0, size * size), tiles);
        Assert.IsFalse(board.IsSolved);

        // The standard parity rule for sliding puzzles.
        var numbers = tiles.Where(t => t != 0).ToArray();
        int inversions = Enumerable.Range(0, numbers.Length)
            .Sum(i => numbers.Skip(i + 1).Count(later => later < numbers[i]));
        int gapRowFromBottom = size - board.Gap / size;
        bool solvable = size % 2 == 1 ? inversions % 2 == 0 : (inversions + gapRowFromBottom) % 2 == 1;
        Assert.IsTrue(solvable);
    }

    [Test]
    public void TappingTheNextTileSolvesAndThenRefusesTaps()
    {
        var board = new SlideBoard(3, new[] { 1, 2, 3, 4, 5, 6, 7, 0, 8 });
        Assert.IsTrue(board.Tap(8));
        Assert.AreEqual(1, board.Moves);
        Assert.IsTrue(board.IsSolved);
        Assert.IsFalse(board.Tap(7));
    }

    [Test]
    public void TappingFartherAwayMovesSeveralTiles()
    {
        var board = new SlideBoard(3, new[] { 0, 1, 2, 4, 5, 3, 7, 8, 6 });
        Assert.IsTrue(board.Tap(2));
        CollectionAssert.AreEqual(new[] { 1, 2, 0, 4, 5, 3, 7, 8, 6 }, Tiles(board));
        Assert.AreEqual(2, board.Moves);
        Assert.IsTrue(board.Tap(8));
        Assert.IsTrue(board.IsSolved);
    }

    [Test]
    public void TilesOutsideTheGapsRowAndColumnDoNotMove()
    {
        var board = SlideBoard.Shuffled(4, 3);
        int gap = board.Gap;
        int diagonal = Enumerable.Range(0, 16).First(c => c / 4 != gap / 4 && c % 4 != gap % 4);
        Assert.IsFalse(board.Tap(diagonal));
        Assert.IsFalse(board.Tap(gap));
        Assert.AreEqual(0, board.Moves);
    }
}
