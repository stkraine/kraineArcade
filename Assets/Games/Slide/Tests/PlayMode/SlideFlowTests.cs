using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SlideFlowTests
{
    private int _size, _best;

    [SetUp]
    public void Save()
    {
        _size = PlayerPrefs.GetInt("Slide.Size", 3);
        _best = BestScores.Get("Slide");
        PlayerPrefs.SetInt("Slide.Size", 3);
        PlayerPrefs.DeleteKey(BestScores.Key("Slide"));
    }

    [TearDown]
    public void Restore()
    {
        PlayerPrefs.SetInt("Slide.Size", _size);
        PlayerPrefs.SetInt(BestScores.Key("Slide"), _best);
    }

    [UnityTest]
    public IEnumerator SolveKeepBestAndChangeSize()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlaySlideButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<SlideGameController>();

        controller.Start(new SlideBoard(3, new[] { 1, 2, 3, 4, 5, 6, 7, 0, 8 }));
        yield return null;
        Click("Tile8");
        Assert.IsTrue(controller.IsOver);
        Assert.AreEqual(1, BestScores.Get("Slide"));
        yield return new WaitForSecondsRealtime(1.6f);
        Click("PrimaryButton"); // PLAY AGAIN
        yield return null;
        Assert.AreEqual(0, controller.Board.Moves);

        Click("PauseButton");
        yield return null;
        Click("SizeChoice");
        yield return null;
        Assert.AreEqual(4, controller.Board.Size);
        Assert.IsTrue(controller.IsPaused);
        Assert.AreEqual(0, controller.BestScore);
    }

    private static void Click(string name)
    {
        var button = Object.FindObjectsByType<Button>().First(b => b.name == name);
        Assert.IsTrue(button.interactable, name);
        button.onClick.Invoke();
    }
}
