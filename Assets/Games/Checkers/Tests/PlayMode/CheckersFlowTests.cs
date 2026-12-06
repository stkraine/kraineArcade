using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class CheckersFlowTests
{
    private int _mode, _won;

    [SetUp]
    public void Save()
    {
        _mode = PlayerPrefs.GetInt("Checkers.Mode", 0);
        _won = BestScores.Get("Checkers");
        PlayerPrefs.SetInt("Checkers.Mode", 0);
        PlayerPrefs.DeleteKey(BestScores.Key("Checkers"));
    }

    [TearDown]
    public void Restore()
    {
        PlayerPrefs.SetInt("Checkers.Mode", _mode);
        PlayerPrefs.SetInt(BestScores.Key("Checkers"), _won);
    }

    [UnityTest]
    public IEnumerator ComputerRepliesAndAWinCounts()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayCheckersButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<CheckersGameController>();

        var first = controller.Board.Steps()[0];
        Click("Cell" + first.From);
        Assert.AreEqual(first.From, controller.Selected);
        Click("Cell" + first.To);
        Assert.AreEqual(2, controller.Board.Current);
        Assert.IsTrue(controller.IsComputerTurn);
        var other = controller.Board.Steps()[0];
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(1, controller.Board.Current, "The computer has replied.");

        Click("PauseButton");
        yield return null;
        Click("ModeChoice");
        yield return null;
        Click("ModeChoice");
        yield return null;
        Assert.AreEqual(CheckersMode.TwoPlayers, controller.Mode);
        Click("MainMenuButton");
        yield return null;
        yield return null;
        Assert.AreEqual(SceneNames.Home, SceneManager.GetActiveScene().name);

        // Win a game against the computer: one jump captures its last piece.
        PlayerPrefs.SetInt("Checkers.Mode", 0);
        Click("PlayCheckersButton");
        yield return null;
        yield return null;
        controller = Object.FindAnyObjectByType<CheckersGameController>();
        var cells = new int[64];
        cells[4 * 8 + 3] = 1;
        cells[3 * 8 + 4] = 2;
        controller.Begin(new CheckersBoard(cells, 1));
        yield return null;
        Click("Cell" + (4 * 8 + 3));
        Click("Cell" + (2 * 8 + 5));
        Assert.IsTrue(controller.IsOver);
        Assert.AreEqual(1, BestScores.Get("Checkers"));

        yield return new WaitForSecondsRealtime(1.8f);
        Click("PrimaryButton"); // PLAY AGAIN
        yield return null;
        Assert.IsFalse(controller.IsOver);
        Assert.AreEqual(12, controller.Board.Count(1));
    }

    private static void Click(string name)
    {
        var button = Object.FindObjectsByType<Button>().First(b => b.name == name);
        Assert.IsTrue(button.interactable, name);
        button.onClick.Invoke();
    }
}
