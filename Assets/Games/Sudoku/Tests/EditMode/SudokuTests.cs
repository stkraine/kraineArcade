using System.Linq;
using NUnit.Framework;

public class SudokuTests
{
    [Test]
    public void PuzzlesHaveNoConflictsAndNeedNoGuessing([Range(0, 3)] int level, [Range(1, 5)] int seed)
    {
        var rules = SudokuLevel.All[level];
        var board = SudokuGenerator.Create(rules, seed);
        var puzzle = Enumerable.Range(0, board.CellCount).Select(board.Value).ToArray();

        Assert.IsFalse(Enumerable.Range(0, board.CellCount).Any(board.HasConflict));
        Assert.IsTrue(SudokuGenerator.SolvableWithoutGuessing(rules, puzzle));
        // Removal can stop a little short of the target, but never goes past it.
        Assert.That(board.CellCount - board.EmptyCount, Is.InRange(rules.Givens, rules.Givens + 8));
    }

    private static SudokuBoard Mini() => new SudokuBoard(SudokuLevel.All[0], new[]
    {
        1, 2, 3, 4,
        3, 4, 1, 2,
        2, 1, 4, 3,
        4, 3, 2, 0
    });

    [Test]
    public void RepeatedNumbersAreMarkedAndNotSolved()
    {
        var board = Mini();
        Assert.IsTrue(board.Set(15, 2));
        Assert.IsTrue(board.HasConflict(15));
        Assert.IsFalse(board.IsSolved);
        Assert.IsTrue(board.Set(15, 1));
        Assert.IsTrue(board.IsSolved);
    }

    [Test]
    public void StartingNumbersCannotChange()
    {
        var board = Mini();
        Assert.IsFalse(board.Set(0, 0));
        Assert.AreEqual(1, board.Value(0));
    }

    [Test]
    public void SaveAndLoadKeepProgress()
    {
        var board = Mini();
        board.Set(15, 3);
        var loaded = SudokuBoard.Load(board.Level, board.Save());
        Assert.AreEqual(3, loaded.Value(15));
        Assert.IsFalse(loaded.IsGiven(15));
        Assert.IsTrue(loaded.IsGiven(0));
    }

    [TestCase("")]
    [TestCase("nonsense|nonsense")]
    [TestCase("1234|1234")]
    public void BadSavesAreIgnored(string text)
    {
        Assert.IsNull(SudokuBoard.Load(SudokuLevel.All[0], text));
    }
}
