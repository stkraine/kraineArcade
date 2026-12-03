using System.Linq;
using NUnit.Framework;

[TestFixture]
public class TetrisRulesTests
{
    // Rows listed top to bottom, as the piece looks on screen.
    [TestCase(TetrominoType.I, "XXXX")]
    [TestCase(TetrominoType.O, "XX/XX")]
    [TestCase(TetrominoType.T, ".X./XXX")]
    [TestCase(TetrominoType.S, ".XX/XX.")]
    [TestCase(TetrominoType.Z, "XX./.XX")]
    [TestCase(TetrominoType.J, "X../XXX")]
    [TestCase(TetrominoType.L, "..X/XXX")]
    public void SpawnShape_MatchesGuideline(TetrominoType type, string expected)
    {
        var cells = new Tetromino(type).GetCells();
        int minX = cells.Min(c => c.X), maxX = cells.Max(c => c.X);
        int minY = cells.Min(c => c.Y), maxY = cells.Max(c => c.Y);
        var rows = Enumerable.Range(0, maxY - minY + 1).Select(r => new string(
            Enumerable.Range(minX, maxX - minX + 1)
                .Select(x => cells.Any(c => c.X == x && c.Y == maxY - r) ? 'X' : '.')
                .ToArray()));
        Assert.AreEqual(expected, string.Join("/", rows));
    }

    [TestCase(TetrominoType.I, 3, 6, 20)]
    [TestCase(TetrominoType.O, 4, 5, 20)]
    [TestCase(TetrominoType.T, 3, 5, 20)]
    [TestCase(TetrominoType.S, 3, 5, 20)]
    [TestCase(TetrominoType.Z, 3, 5, 20)]
    [TestCase(TetrominoType.J, 3, 5, 20)]
    [TestCase(TetrominoType.L, 3, 5, 20)]
    public void Spawn_IsCenteredJustAboveVisibleField(TetrominoType type, int left, int right, int bottom)
    {
        var cells = new Tetromino(type).GetCells();
        Assert.AreEqual(left, cells.Min(c => c.X));
        Assert.AreEqual(right, cells.Max(c => c.X));
        Assert.AreEqual(bottom, cells.Min(c => c.Y));
    }

    [TestCase(TetrominoType.T)]
    [TestCase(TetrominoType.S)]
    [TestCase(TetrominoType.Z)]
    [TestCase(TetrominoType.J)]
    [TestCase(TetrominoType.L)]
    public void RotationStates_AreQuarterTurnsAboutTheCenter(TetrominoType type)
    {
        for (int state = 0; state < 4; state++)
        {
            var expected = Tetromino.GetLocalCells(type, (RotationState)state)
                .Select(c => (1 + (c.Y - 2), 2 - (c.X - 1)));
            var actual = Tetromino.GetLocalCells(type, (RotationState)((state + 1) % 4))
                .Select(c => (c.X, c.Y));
            CollectionAssert.AreEquivalent(expected, actual, $"{type} from state {state}");
        }
    }

    [Test]
    public void NewPiece_DropsOneRowIntoView()
    {
        var game = new TetrisGame(1);
        Assert.AreEqual(19, game.ActivePiece.GetCells().Min(c => c.Y));
    }

    [Test]
    public void LevelOne_FallsOneRowPerSecond()
    {
        Assert.AreEqual(1000, new TetrisGame(1).GetFallIntervalMs());
    }

    [Test]
    public void StartLevel_SurvivesLineClear()
    {
        var game = new TetrisGame(1, 5);
        FillRow(game, 0, except: -1);
        game.HardDrop();
        Assert.AreEqual(1, game.LinesClearedTotal);
        Assert.AreEqual(5, game.Level);
    }

    [Test]
    public void TSpinDouble_WithBothFrontCorners_IsNotScoredAsMini()
    {
        var game = new TetrisGame(1);
        // Slot for a south-facing T at columns 3-5 with an overhang on the left.
        FillRow(game, 0, except: 4);
        for (int x = 0; x < 10; x++)
            if (x < 3 || x > 5) game.Board.SetCell(x, 1, TetrominoType.I);
        game.Board.SetCell(3, 2, TetrominoType.I);

        var piece = new Tetromino(TetrominoType.T)
        {
            Rotation = RotationState.East,
            Position = new GridPosition(3, -1)
        };
        game.SetActivePiece(piece);
        Assert.IsTrue(game.Rotate(true));
        Assert.AreEqual(RotationState.South, game.ActivePiece.Rotation);
        game.HardDrop();

        Assert.AreEqual(2, game.LinesClearedTotal);
        Assert.AreEqual(1200, game.Score);
    }

    [Test]
    public void LockDelay_CannotBeStalledPastResetLimit()
    {
        var game = new TetrisGame(1);
        while (game.Move(0, -1)) { }
        var first = game.ActivePiece;
        for (int i = 0; i < 60 && game.Board.GetCell(0, 0) == null; i++)
        {
            game.Move(i % 2 == 0 ? 1 : -1, 0);
            game.Tick(0.1f);
            if (game.ActivePiece.Position.Y > first.Position.Y) return; // locked and respawned
        }
        Assert.Fail("Piece never locked.");
    }

    private static void FillRow(TetrisGame game, int y, int except)
    {
        for (int x = 0; x < 10; x++)
            if (x != except) game.Board.SetCell(x, y, TetrominoType.I);
    }
}

[TestFixture]
public class PieceLockTests
{
    [Test]
    public void LineClear_ReportsRowsAndPoints()
    {
        var game = new TetrisGame(1);
        for (int x = 0; x < 10; x++) game.Board.SetCell(x, 0, TetrominoType.I);
        for (int x = 3; x < 7; x++) game.Board.SetCell(x, 0, null);
        game.SetActivePiece(new Tetromino(TetrominoType.I));
        PieceLock info = null;
        game.PieceLocked += locked => info = locked;

        int dropped = game.HardDrop();

        CollectionAssert.AreEqual(new[] { 0 }, info.Rows);
        Assert.AreEqual(100, info.Points);
        Assert.AreEqual(100 + dropped * 2, game.Score);
    }
}
