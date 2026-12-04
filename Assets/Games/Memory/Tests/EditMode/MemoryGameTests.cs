using System.Linq;
using NUnit.Framework;

public class MemoryGameTests
{
    private static int Partner(MemoryGame game, int card) =>
        Enumerable.Range(0, game.CardCount).First(i => i != card && game.Picture(i) == game.Picture(card));

    private static int Other(MemoryGame game, int card) =>
        Enumerable.Range(0, game.CardCount).First(i => game.Picture(i) != game.Picture(card));

    [TestCase(6)]
    [TestCase(8)]
    [TestCase(10)]
    public void DealsEachPictureExactlyTwice(int pairs)
    {
        var game = new MemoryGame(pairs, 1);
        var groups = Enumerable.Range(0, game.CardCount).GroupBy(game.Picture).ToList();
        Assert.AreEqual(pairs, groups.Count);
        Assert.IsTrue(groups.All(g => g.Count() == 2));
    }

    [Test]
    public void MatchingPairStaysUp()
    {
        var game = new MemoryGame(6, 1);
        Assert.AreEqual(FlipResult.First, game.Flip(0));
        Assert.AreEqual(FlipResult.Match, game.Flip(Partner(game, 0)));
        Assert.AreEqual(CardState.Matched, game.State(0));
        Assert.AreEqual(1, game.Moves);
        Assert.AreEqual(1, game.Found);
    }

    [Test]
    public void MismatchTurnsBackWhenTheNextCardIsTapped()
    {
        var game = new MemoryGame(6, 1);
        int other = Other(game, 0);
        game.Flip(0);
        Assert.AreEqual(FlipResult.Mismatch, game.Flip(other));
        int third = Enumerable.Range(0, game.CardCount).First(i => i != 0 && i != other);
        Assert.AreEqual(FlipResult.First, game.Flip(third));
        Assert.AreEqual(CardState.FaceDown, game.State(0));
        Assert.AreEqual(CardState.FaceDown, game.State(other));
    }

    [Test]
    public void TappingAShowingCardDoesNothing()
    {
        var game = new MemoryGame(6, 1);
        game.Flip(0);
        Assert.AreEqual(FlipResult.Ignored, game.Flip(0));
        Assert.AreEqual(0, game.Moves);
    }

    [Test]
    public void FindingEveryPairWins()
    {
        var game = new MemoryGame(8, 1);
        var last = FlipResult.Ignored;
        for (int i = 0; i < game.CardCount; i++)
        {
            if (game.State(i) != CardState.FaceDown) continue;
            game.Flip(i);
            last = game.Flip(Partner(game, i));
        }
        Assert.AreEqual(FlipResult.Won, last);
        Assert.IsTrue(game.IsWon);
        Assert.AreEqual(8, game.Moves);
    }

    [TestCase(9, 0, true, true)]
    [TestCase(9, 12, true, true)]
    [TestCase(15, 12, true, false)]
    [TestCase(0, 12, true, false)]
    [TestCase(15, 12, false, true)]
    [TestCase(9, 12, false, false)]
    public void BestScoreRespectsDirection(int score, int best, bool lowerIsBetter, bool beats)
    {
        Assert.AreEqual(beats, BestScores.Beats(score, best, lowerIsBetter));
    }
}
