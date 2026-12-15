using NUnit.Framework;
using UnityEngine;

public class SteerStripTests
{
    // The pivot is the top-left corner, as the game builds its strip.
    private static readonly Rect Strip = new Rect(0f, -160f, 1000f, 160f);

    [Test]
    public void TouchingTheMiddleOfTheStripIsStraightUp()
    {
        Assert.AreEqual(0f, SteerStrip.Offset(Strip, new Vector2(500f, -80f)), 0.001f);
    }

    [Test]
    public void TouchingEitherSideSteersThatWay()
    {
        Assert.AreEqual(1f, SteerStrip.Offset(Strip, new Vector2(1000f, -80f)), 0.001f);
        Assert.AreEqual(-1f, SteerStrip.Offset(Strip, new Vector2(0f, -80f)), 0.001f);
        Assert.AreEqual(0.5f, SteerStrip.Offset(Strip, new Vector2(750f, -80f)), 0.001f);
    }
}
