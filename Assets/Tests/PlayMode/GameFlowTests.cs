using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class GameFlowTests
{
    [UnityTest]
    public IEnumerator HomeToTetris_PlayPauseGameOverRestartAndQuit()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;

        Click("PlayTetrisButton");
        yield return null;
        yield return null;
        Assert.AreEqual(SceneNames.Tetris, SceneManager.GetActiveScene().name);
        var controller = Object.FindAnyObjectByType<TetrisGameController>();

        int x = controller.Game.ActivePiece.Position.X;
        Touch("←");
        Assert.AreEqual(x - 1, controller.Game.ActivePiece.Position.X);

        Touch("DROP");
        Assert.Greater(controller.Game.Score, 0);

        Click("PAUSE");
        yield return null;
        Assert.IsTrue(controller.IsPaused);
        Click("RESUME");
        Assert.IsFalse(controller.IsPaused);

        for (int i = 0; i < 100 && !controller.Game.IsGameOver; i++)
            controller.HardDrop();
        Assert.IsTrue(controller.Game.IsGameOver);
        yield return null;

        Click("RESUME"); // relabelled PLAY AGAIN
        Assert.IsFalse(controller.Game.IsGameOver);
        Assert.AreEqual(0, controller.Game.Score);

        Click("MENU");
        yield return null;
        yield return null;
        Assert.AreEqual(SceneNames.Home, SceneManager.GetActiveScene().name);
    }

    private static Button Find(string name) =>
        Object.FindObjectsByType<Button>().First(b => b.name == name);

    private static void Click(string name) => Find(name).onClick.Invoke();

    private static void Touch(string name)
    {
        var target = Find(name).gameObject;
        var data = new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
    }

    private int _savedBestScore;

    [SetUp]
    public void SaveBestScore() => _savedBestScore = PlayerPrefs.GetInt(TetrisGameController.BestScoreKey, 0);

    [TearDown]
    public void RestoreBestScore() => PlayerPrefs.SetInt(TetrisGameController.BestScoreKey, _savedBestScore);
}
