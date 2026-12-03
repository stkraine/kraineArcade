using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class TetrisFlowTests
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
        Assert.AreEqual(TetrisCatalogEntry.SceneName, SceneManager.GetActiveScene().name);
        var controller = Object.FindAnyObjectByType<TetrisGameController>();

        var view = controller.GetComponent<TetrisView>();
        int x = controller.Game.ActivePiece.Position.X;
        view.Pad.Tap(view.LeftKey);
        Assert.AreEqual(x - 1, controller.Game.ActivePiece.Position.X);

        view.Pad.Tap(Key("DropKey"));
        Assert.Greater(controller.Game.Score, 0);

        Click("PauseButton");
        yield return null;
        Assert.IsTrue(controller.IsPaused);
        Click("PrimaryButton"); // RESUME
        Assert.IsFalse(controller.IsPaused);
        yield return null;

        for (int i = 0; i < 100 && !controller.Game.IsGameOver; i++)
            controller.HardDrop();
        Assert.IsTrue(controller.Game.IsGameOver);
        yield return null;
        yield return null;

        Assert.IsFalse(Find("PrimaryButton").interactable, "A late tap must not skip the results.");
        yield return new WaitForSecondsRealtime(0.6f);
        Assert.IsTrue(Find("PrimaryButton").interactable);

        Click("PrimaryButton"); // PLAY AGAIN
        Assert.IsFalse(controller.Game.IsGameOver);
        Assert.AreEqual(0, controller.Game.Score);
        yield return null;

        Click("PauseButton");
        yield return null;
        Click("MainMenuButton");
        yield return null;
        yield return null;
        Assert.AreEqual(SceneNames.Home, SceneManager.GetActiveScene().name);
    }

    private static RectTransform Key(string name) =>
        (RectTransform)Find(name).transform;

    private static Button Find(string name) =>
        Object.FindObjectsByType<Button>().First(b => b.name == name);

    private static void Click(string name) => Find(name).onClick.Invoke();

    private int _savedBestScore;

    [SetUp]
    public void SaveBestScore() => _savedBestScore = PlayerPrefs.GetInt(BestScores.Key("Tetris"), 0);

    [TearDown]
    public void RestoreBestScore() => PlayerPrefs.SetInt(BestScores.Key("Tetris"), _savedBestScore);
}
