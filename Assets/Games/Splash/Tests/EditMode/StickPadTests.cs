using NUnit.Framework;
using UnityEngine;

public class StickPadTests
{
    // A pad whose pivot is its top-left corner, which is how the game builds them: local points run from
    // (0, 0) at the top-left to (width, -height) at the bottom-right.
    private static readonly Rect Pad = new Rect(0f, -470f, 470f, 470f);

    [Test]
    public void TouchingTheMiddleOfThePadIsNoPushAtAll()
    {
        Assert.AreEqual(Vector2.zero, StickPad.Offset(Pad, new Vector2(235f, -235f)));
    }

    [Test]
    public void TouchingTheEdgesPushesThatWay()
    {
        var right = StickPad.Offset(Pad, new Vector2(470f, -235f));
        Assert.AreEqual(1f, right.x, 0.001f);
        Assert.AreEqual(0f, right.y, 0.001f);
        var up = StickPad.Offset(Pad, new Vector2(235f, 0f));
        Assert.AreEqual(0f, up.x, 0.001f);
        Assert.AreEqual(1f, up.y, 0.001f); // local y points up, so the top edge is +y here
        var left = StickPad.Offset(Pad, new Vector2(0f, -235f));
        Assert.AreEqual(-1f, left.x, 0.001f);
    }

    [Test]
    public void ALightTouchIsAGentlePushAndALongOneIsCapped()
    {
        Assert.AreEqual(0.5f, StickPad.Offset(Pad, new Vector2(235f + 117.5f, -235f)).x, 0.001f);
        Assert.AreEqual(1f, StickPad.Offset(Pad, new Vector2(2000f, -235f)).magnitude, 0.001f);
    }
}
