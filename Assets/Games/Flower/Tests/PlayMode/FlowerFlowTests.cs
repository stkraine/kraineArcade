using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class FlowerFlowTests
{
    private int _size, _cleared;

    [SetUp]
    public void Save()
    {
        _size = PlayerPrefs.GetInt("Flower.Size", 0);
        _cleared = BestScores.Get("Flower");
        PlayerPrefs.SetInt("Flower.Size", 0);
        PlayerPrefs.DeleteKey(BestScores.Key("Flower"));
    }

    [TearDown]
    public void Restore()
    {
        PlayerPrefs.SetInt("Flower.Size", _size);
        PlayerPrefs.SetInt(BestScores.Key("Flower"), _cleared);
    }

    [UnityTest]
    public IEnumerator MarkClearLoseAndChangeSize()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayFlowerButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<FlowerGameController>();

        var field = new FlowerField(6, 6, 1);
        field.PlantAt(35);
        controller.Start(field);
        yield return null;
        Click("ModeButton");
        Click("Cell35");
        Assert.IsTrue(field.IsMarked(35));
        Click("ModeButton");
        Click("Cell0");
        Assert.IsTrue(field.IsWon);
        Assert.AreEqual(1, BestScores.Get("Flower"));

        yield return new WaitForSecondsRealtime(2.2f);
        Click("PrimaryButton"); // PLAY AGAIN
        yield return null;
        field = new FlowerField(6, 6, 1);
        field.PlantAt(35);
        controller.Start(field);
        yield return null;
        Click("Cell35");
        Assert.IsTrue(field.IsLost);
        Assert.AreEqual(1, BestScores.Get("Flower"), "A loss does not count.");

        yield return new WaitForSecondsRealtime(2.2f);
        Click("SizeChoice");
        yield return null;
        Assert.AreEqual(64, controller.Field.CellCount);
        Assert.IsTrue(controller.IsPaused);
    }

    private static void Click(string name)
    {
        var button = Object.FindObjectsByType<Button>().First(b => b.name == name);
        Assert.IsTrue(button.interactable, name);
        button.onClick.Invoke();
    }
}
