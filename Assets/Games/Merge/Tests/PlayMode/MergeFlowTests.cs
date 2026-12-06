using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MergeFlowTests
{
    private int _best;

    [SetUp]
    public void Save()
    {
        _best = BestScores.Get("Merge");
        PlayerPrefs.DeleteKey(BestScores.Key("Merge"));
    }

    [TearDown]
    public void Restore() => PlayerPrefs.SetInt(BestScores.Key("Merge"), _best);

    [UnityTest]
    public IEnumerator SwipeUndoPauseFinishRestartAndQuit()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayMergeButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<MergeGameController>();

        // Two tiles that can meet, so the swipe always changes something and scores.
        var cells = new int[16];
        cells[0] = cells[1] = 1;
        controller.Begin(new MergeBoard(cells, new System.Random(1)));
        yield return null;
        controller.Swipe(MergeDirection.Left);
        Assert.AreEqual(4, controller.Board.Score);
        yield return new WaitForSeconds(0.4f);
        Click("UndoButton");
        Assert.AreEqual(0, controller.Board.Score);

        Click("PauseButton");
        yield return null;
        controller.Swipe(MergeDirection.Left);
        Assert.AreEqual(0, controller.Board.Score, "Swipes are ignored while paused.");
        Click("NewGame");
        yield return null;
        Assert.IsTrue(controller.IsPaused);
        Click("PrimaryButton"); // KEEP GOING
        yield return null;

        // A full board with nothing to join: the game is over.
        controller.Begin(new MergeBoard(new[] { 1, 2, 1, 2, 2, 1, 2, 1, 1, 2, 1, 2, 2, 1, 2, 1 }, new System.Random(1)));
        yield return null;
        Assert.IsTrue(controller.IsOver);
        yield return new WaitForSecondsRealtime(1.6f);
        Click("PrimaryButton"); // PLAY AGAIN
        yield return null;
        Assert.IsFalse(controller.IsOver);

        Click("PauseButton");
        yield return null;
        Click("MainMenuButton");
        yield return null;
        yield return null;
        Assert.AreEqual(SceneNames.Home, SceneManager.GetActiveScene().name);
    }

    private static void Click(string name)
    {
        var button = Object.FindObjectsByType<Button>().First(b => b.name == name);
        Assert.IsTrue(button.interactable, name);
        button.onClick.Invoke();
    }
}
