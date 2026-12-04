using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class FourFlowTests
{
    private int _mode, _won;

    [SetUp]
    public void Save()
    {
        _mode = PlayerPrefs.GetInt("FourInARow.Mode", 0);
        _won = BestScores.Get("FourInARow");
        PlayerPrefs.SetInt("FourInARow.Mode", 0);
        PlayerPrefs.DeleteKey(BestScores.Key("FourInARow"));
    }

    [TearDown]
    public void Restore()
    {
        PlayerPrefs.SetInt("FourInARow.Mode", _mode);
        PlayerPrefs.SetInt(BestScores.Key("FourInARow"), _won);
    }

    [UnityTest]
    public IEnumerator ComputerRepliesAndTwoPlayersCanFinish()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayFourInARowButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<FourGameController>();

        Click("Column3");
        Assert.IsTrue(controller.IsComputerTurn);
        Click("Column3");
        Assert.AreEqual(1, controller.Board.MoveCount, "Taps are ignored while the computer thinks.");
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(2, controller.Board.MoveCount);

        Click("PauseButton");
        yield return null;
        Click("ModeChoice");
        yield return null;
        Click("ModeChoice");
        yield return null;
        Assert.AreEqual(FourMode.TwoPlayers, controller.Mode);
        Click("PrimaryButton"); // KEEP GOING
        yield return null;

        foreach (var column in new[] { 0, 1, 0, 1, 0, 1, 0 }) Click("Column" + column);
        Assert.AreEqual(1, controller.Board.Winner);
        Assert.AreEqual(0, BestScores.Get("FourInARow"), "Two-player games do not count.");

        yield return new WaitForSecondsRealtime(2f);
        Click("PrimaryButton"); // PLAY AGAIN
        yield return null;
        Assert.AreEqual(0, controller.Board.MoveCount);
    }

    private static void Click(string name)
    {
        var button = Object.FindObjectsByType<Button>().First(b => b.name == name);
        Assert.IsTrue(button.interactable, name);
        button.onClick.Invoke();
    }
}
