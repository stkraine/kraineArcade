using NUnit.Framework;

[TestFixture]
public class KeyRepeaterTests
{
    [Test]
    public void RepeatsOnlyAfterDelay()
    {
        var repeater = new KeyRepeater(0.2f, 0.1f);
        Assert.AreEqual(0, repeater.Update(1, 0.016f));
        Assert.AreEqual(0, repeater.Update(1, 0.25f));
        Assert.AreEqual(1, repeater.Update(1, 0.06f));
    }

    [Test]
    public void ChangingDirectionRestartsDelay()
    {
        var repeater = new KeyRepeater(0.2f, 0.1f);
        repeater.Update(1, 0.016f);
        repeater.Update(1, 0.5f);
        Assert.AreEqual(0, repeater.Update(-1, 0.5f));
        Assert.AreEqual(0, repeater.Update(-1, 0.1f));
    }
}
