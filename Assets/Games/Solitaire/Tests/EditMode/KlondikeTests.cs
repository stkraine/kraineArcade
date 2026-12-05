using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

[TestFixture]
public class KlondikeTests
{
    private const int Spades = 0, Hearts = 13, Clubs = 39;

    private static int All => Klondike.PileCount;

    [Test]
    public void DealHasEveryCardOnceInTheUsualLayout()
    {
        var game = new Klondike(new Random(1));
        var cards = Enumerable.Range(0, All).SelectMany(p => game.Pile(p)).ToArray();
        CollectionAssert.AreEquivalent(Enumerable.Range(0, 52), cards);
        Assert.AreEqual(24, game.Pile(Klondike.Stock).Count);
        for (int c = 0; c < 7; c++)
        {
            int pile = Klondike.FirstColumn + c;
            Assert.AreEqual(c + 1, game.Pile(pile).Count);
            Assert.IsTrue(game.IsFaceUp(pile, c));
            if (c > 0) Assert.IsFalse(game.IsFaceUp(pile, c - 1));
        }
    }

    [Test]
    public void ColumnsBuildDownInAlternatingColours()
    {
        var game = new Klondike(new Dictionary<int, int[]>
        {
            { 6, new[] { Spades + 7 } },   // 8 of spades
            { 7, new[] { Hearts + 6 } },   // 7 of hearts
            { 8, new[] { Clubs + 6 } },    // 7 of clubs
        });
        Assert.IsFalse(game.Move(7, 0, 8));
        Assert.IsTrue(game.Move(7, 0, 6));
        Assert.IsFalse(game.CanMove(8, 0, 6), "A 7 cannot go on a 7.");
    }

    [Test]
    public void OnlyKingsFillSpacesAndOnlyAcesStartFoundations()
    {
        var game = new Klondike(new Dictionary<int, int[]>
        {
            { 6, new[] { Spades + 12 } }, { 7, new[] { Hearts } }, { 8, new[] { Clubs + 4 } },
        });
        Assert.IsTrue(game.CanMove(6, 0, 9));
        Assert.IsFalse(game.CanMove(8, 0, 9));
        Assert.IsTrue(game.CanMove(7, 0, 2));
        Assert.IsFalse(game.CanMove(8, 0, 2));
        Assert.AreEqual(-1, game.BestTarget(6, 0), "A lone king has nowhere useful to go.");
    }

    [Test]
    public void DrawingCyclesTheStockAndKeepsItsOrder()
    {
        var game = new Klondike(new Random(2));
        var stock = game.Pile(Klondike.Stock).ToArray();
        for (int i = 0; i < 24; i++) game.Draw();
        Assert.AreEqual(0, game.Pile(Klondike.Stock).Count);
        game.Draw();
        CollectionAssert.AreEqual(stock, game.Pile(Klondike.Stock));
    }

    [Test]
    public void DrawThreeTurnsThreeCards()
    {
        var game = new Klondike(new Random(2), 3);
        game.Draw();
        Assert.AreEqual(3, game.Pile(Klondike.Waste).Count);
        Assert.IsFalse(game.CanLift(Klondike.Waste, 1), "Only the top waste card can be taken.");
    }

    [Test]
    public void MovingUncoversTheCardBelowAndUndoHidesItAgain()
    {
        var random = new Random(3);
        for (int attempt = 0; attempt < 200; attempt++)
        {
            var game = new Klondike(random);
            for (int from = 7; from < All; from++)
            {
                int top = game.Pile(from).Count - 1;
                int to = game.BestTarget(from, top);
                if (to < 0) continue;
                game.Move(from, top, to);
                Assert.IsTrue(game.IsFaceUp(from, top - 1));
                game.Undo();
                Assert.IsFalse(game.IsFaceUp(from, top - 1));
                Assert.AreEqual(top + 1, game.Pile(from).Count);
                return;
            }
        }
        Assert.Fail("No deal had an opening move.");
    }

    [Test]
    public void AClearedTableCanFinishByItself()
    {
        // Each suit in its own column, ace on top.
        var piles = new Dictionary<int, int[]>();
        for (int suit = 0; suit < 4; suit++)
            piles[Klondike.FirstColumn + suit] = Enumerable.Range(0, 13).Select(r => suit * 13 + 12 - r).ToArray();
        var game = new Klondike(piles);
        Assert.IsTrue(game.CanFinish);
        int played = 0;
        while (game.PlayOneToFoundation()) played++;
        Assert.AreEqual(52, played);
        Assert.IsTrue(game.IsWon);
        Assert.IsFalse(game.CanUndo);
    }
}
