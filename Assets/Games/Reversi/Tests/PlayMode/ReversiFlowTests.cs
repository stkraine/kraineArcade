using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class ReversiFlowTests
{
    private int _mode, _won;

    [SetUp]
    public void Save()
    {
        _mode = PlayerPrefs.GetInt("Reversi.Mode", 0);
        _won = BestScores.Get("Reversi");
        PlayerPrefs.SetInt("Reversi.Mode", 0);
        PlayerPrefs.DeleteKey(BestScores.Key("Reversi"));
    }

    [TearDown]
    public void Restore()
    {
        PlayerPrefs.SetInt("Reversi.Mode", _mode);
        PlayerPrefs.SetInt(BestScores.Key("Reversi"), _won);
    }

    [UnityTest]
    public IEnumerator ComputerRepliesAndTwoPlayersCanFinish()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayReversiButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<ReversiGameController>();

        Click("Cell19");
        Assert.IsTrue(controller.IsComputerTurn);
        int computerCell = controller.Board.Moves().First();
        Click("Cell" + computerCell);
        Assert.AreEqual(0, controller.Board.Cell(computerCell), "Taps are ignored while the computer thinks.");
        yield return new WaitForSeconds(1.4f);
        Assert.AreEqual(6, controller.Board.Count(1) + controller.Board.Count(2));

        Click("PauseButton");
        yield return null;
        Click("ModeChoice");
        yield return null;
        Click("ModeChoice");
        yield return null;
        Assert.AreEqual(ReversiMode.TwoPlayers, controller.Mode);
        Click("PrimaryButton"); // KEEP GOING
        yield return null;

        while (!controller.Board.IsOver) Click("Cell" + controller.Board.Moves().First());
        Assert.AreEqual(0, BestScores.Get("Reversi"), "Two-player games do not count.");

        yield return new WaitForSecondsRealtime(2.5f);
        Click("PrimaryButton"); // PLAY AGAIN
        yield return null;
        Assert.AreEqual(4, controller.Board.Count(1) + controller.Board.Count(2));
    }

    private static void Click(string name)
    {
        var button = Object.FindObjectsByType<Button>().First(b => b.name == name);
        Assert.IsTrue(button.interactable, name);
        button.onClick.Invoke();
    }
}
