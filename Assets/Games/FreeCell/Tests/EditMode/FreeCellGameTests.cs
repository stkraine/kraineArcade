using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

[TestFixture]
public class FreeCellGameTests
{
    private const int Spades = 0, Hearts = 13, Diamonds = 26, Clubs = 39;
    private const int Cell0 = 0, Foundation0 = 4, Col0 = 8;

    private static FreeCellGame Position(params (int pile, int[] cards)[] piles) =>
        new FreeCellGame(piles.ToDictionary(p => p.pile, p => p.cards));

    [Test]
    public void DealHasEveryCardOnceInEightColumns()
    {
        var game = new FreeCellGame(new Random(1));
        var cards = Enumerable.Range(0, FreeCellGame.PileCount).SelectMany(p => game.Pile(p)).ToArray();
        CollectionAssert.AreEquivalent(Enumerable.Range(0, 52), cards);
        for (int c = 0; c < 8; c++) Assert.AreEqual(c < 4 ? 7 : 6, game.Pile(Col0 + c).Count);
    }

    [Test]
    public void FreeCellsHoldOneCardEach()
    {
        var game = Position((Col0, new[] { Spades + 4, Hearts + 7 }));
        Assert.IsTrue(game.Move(Col0, 1, Cell0));
        Assert.IsTrue(game.Move(Col0, 0, Cell0 + 1));
        Assert.IsFalse(game.CanMove(Col0, 0, Cell0), "Nothing to move.");
        var again = Position((Col0, new[] { Spades + 4 }), (Cell0, new[] { Hearts + 7 }));
        Assert.IsFalse(again.CanMove(Col0, 0, Cell0), "The cell is taken.");
    }

    [Test]
    public void ColumnsBuildDownInAlternatingColours()
    {
        var game = Position(
            (Col0, new[] { Spades + 7 }),      // 8 of spades
            (Col0 + 1, new[] { Hearts + 6 }),  // 7 of hearts
            (Col0 + 2, new[] { Clubs + 6 }));  // 7 of clubs
        Assert.IsFalse(game.CanMove(Col0 + 2, 0, Col0));
        Assert.IsTrue(game.Move(Col0 + 1, 0, Col0));
    }

    [Test]
    public void FoundationsStartWithAcesAndBuildBySuit()
    {
        var game = Position((Col0, new[] { Hearts + 1, Hearts }), (Col0 + 1, new[] { Clubs }));
        Assert.IsFalse(game.CanMove(Col0, 0, Foundation0), "Only the top card can go.");
        Assert.IsTrue(game.Move(Col0, 1, Foundation0));
        Assert.IsTrue(game.Move(Col0, 0, Foundation0));
        Assert.IsFalse(game.CanMove(Col0 + 1, 0, Foundation0), "A club does not go on hearts.");
    }

    [Test]
    public void SeveralCardsMoveAsFarAsFreeSpacesAllow()
    {
        var game = Position(
            (Col0, new[] { Spades + 7, Hearts + 6, Clubs + 5 }),
            (Col0 + 1, new[] { Diamonds + 8 }));
        for (int c = 2; c < 8; c++) game = AddColumn(game, c);
        Assert.AreEqual(5, game.MaxRun(Col0 + 1), "Four free cells and no empty column.");
        Assert.IsTrue(game.Move(Col0, 0, Col0 + 1));
        Assert.AreEqual(4, game.Pile(Col0 + 1).Count);
    }

    [Test]
    public void EachEmptyColumnDoublesTheRun()
    {
        var game = Position((Col0, new[] { Spades + 7 }), (Col0 + 1, new[] { Diamonds + 8 }));
        // Six empty columns and four free cells.
        Assert.AreEqual(5 << 6, game.MaxRun(Col0 + 1));
        // An empty target column does not count itself.
        Assert.AreEqual(5 << 5, game.MaxRun(Col0 + 2));
    }

    [Test]
    public void FullCellsLimitTheRun()
    {
        var game = Position(
            (Col0, new[] { Spades + 7, Hearts + 6, Clubs + 5 }),
            (Col0 + 1, new[] { Diamonds + 8 }),
            (Cell0, new[] { 1 }), (Cell0 + 1, new[] { 2 }), (Cell0 + 2, new[] { 3 }), (Cell0 + 3, new[] { 4 }));
        for (int c = 2; c < 8; c++) game = AddColumn(game, c);
        Assert.AreEqual(1, game.MaxRun(Col0 + 1));
        Assert.IsFalse(game.CanMove(Col0, 0, Col0 + 1));
    }

    // Fills a column with a card that has nowhere to go, so it is not counted as empty.
    private static FreeCellGame AddColumn(FreeCellGame game, int column)
    {
        var piles = Enumerable.Range(0, FreeCellGame.PileCount).ToDictionary(p => p, p => game.Pile(p).ToArray());
        piles[Col0 + column] = new[] { 20 + column };
        return new FreeCellGame(piles);
    }

    [Test]
    public void OnlyARunCanBeLifted()
    {
        var game = Position((Col0, new[] { Spades + 9, Hearts + 5, Clubs + 4 }));
        Assert.IsFalse(game.CanLift(Col0, 0));
        Assert.IsTrue(game.CanLift(Col0, 1));
        Assert.IsTrue(game.CanLift(Col0, 2));
    }

    [Test]
    public void UndoRestoresTheLastMove()
    {
        var game = Position((Col0, new[] { Spades + 4 }));
        game.Move(Col0, 0, Cell0);
        game.Undo();
        Assert.AreEqual(1, game.Pile(Col0).Count);
        Assert.AreEqual(0, game.Pile(Cell0).Count);
    }

    [Test]
    public void AnOrderedTableCanFinishByItself()
    {
        var piles = new List<(int, int[])>();
        for (int suit = 0; suit < 4; suit++)
            piles.Add((Col0 + suit, Enumerable.Range(0, 13).Select(r => suit * 13 + 12 - r).ToArray()));
        var game = Position(piles.ToArray());
        Assert.IsTrue(game.CanFinish);
        Assert.IsTrue(game.CanUndo == false);
        while (game.PlayOneToFoundation()) { }
        Assert.IsTrue(game.IsWon);
        Assert.IsFalse(game.CanFinish);
    }

    [Test]
    public void ARandomDealIsNotFinishableAtTheStart()
    {
        Assert.IsFalse(new FreeCellGame(new Random(3)).CanFinish);
    }
}
