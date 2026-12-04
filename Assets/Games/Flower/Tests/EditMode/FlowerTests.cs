using System.Linq;
using NUnit.Framework;

public class FlowerTests
{
    private static int[] Open(FlowerField field) =>
        Enumerable.Range(0, field.CellCount).Where(field.IsOpen).ToArray();

    [Test]
    public void FirstDigIsAlwaysAClearPatch([Range(1, 20)] int seed)
    {
        var field = new FlowerField(6, 6, 27, seed);
        field.Dig(14);
        Assert.IsFalse(field.IsLost);
        Assert.AreEqual(0, field.Nearby(14));
        Assert.AreEqual(27, Enumerable.Range(0, 36).Count(field.HasFlower));
    }

    // A 4x4 field with one flower in the bottom right corner.
    private static FlowerField Corner()
    {
        var field = new FlowerField(4, 4, 1);
        field.PlantAt(15);
        return field;
    }

    [Test]
    public void DiggingEmptyGroundSpreadsAndCanWin()
    {
        var field = Corner();
        Assert.IsTrue(field.Dig(0));
        Assert.AreEqual(15, Open(field).Length);
        Assert.IsTrue(field.IsWon);
        Assert.IsFalse(field.Dig(15), "A finished field ignores taps.");
    }

    [Test]
    public void DiggingNextToAFlowerOpensOnlyThatSquare()
    {
        var field = Corner();
        field.Dig(14);
        CollectionAssert.AreEqual(new[] { 14 }, Open(field));
        Assert.AreEqual(1, field.Nearby(14));
        Assert.IsFalse(field.IsOver);
    }

    [Test]
    public void DiggingAFlowerEndsTheGame()
    {
        var field = Corner();
        field.Dig(15);
        Assert.IsTrue(field.IsLost);
        Assert.IsFalse(field.IsWon);
        Assert.AreEqual(15, field.Trodden);
    }

    [Test]
    public void MarkedSquaresAreNotDugByAccident()
    {
        var field = Corner();
        Assert.IsTrue(field.ToggleMark(15));
        Assert.IsFalse(field.Dig(15));
        Assert.IsFalse(field.IsLost);
        field.ToggleMark(15);
        Assert.AreEqual(0, field.MarkCount);
    }
}
