using NUnit.Framework;
using UnityEngine;

public class TiltPadTests
{
    // The pivot is the top-left corner, as the game builds its pads.
    private static readonly Rect Pad = new Rect(0f, -340f, 340f, 340f);

    [Test]
    public void TouchingTheMiddleOfThePadTiltsNothing()
    {
        Assert.AreEqual(Vector2.zero, TiltPad.Offset(Pad, new Vector2(170f, -170f)));
    }

    [Test]
    public void TouchingAnEdgeTiltsThatWay()
    {
        Assert.AreEqual(1f, TiltPad.Offset(Pad, new Vector2(340f, -170f)).x, 0.001f);
        Assert.AreEqual(-1f, TiltPad.Offset(Pad, new Vector2(0f, -170f)).x, 0.001f);
    }
}
