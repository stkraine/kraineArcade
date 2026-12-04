using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class BrickFlowTests
{
    private int _narrow, _best;

    [SetUp]
    public void Save()
    {
        _narrow = PlayerPrefs.GetInt("Bricks.NarrowPaddle", 0);
        _best = BestScores.Get("Bricks");
        PlayerPrefs.SetInt("Bricks.NarrowPaddle", 0);
    }

    [TearDown]
    public void Restore()
    {
        PlayerPrefs.SetInt("Bricks.NarrowPaddle", _narrow);
        PlayerPrefs.SetInt(BestScores.Key("Bricks"), _best);
    }

    [UnityTest]
    public IEnumerator HomeToBricks_LaunchPauseFinishRestartAndQuit()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayBricksButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<BrickGameController>();
        Assert.IsTrue(controller.Game.IsHeld);
        controller.Launch();
        Assert.IsFalse(controller.Game.IsHeld);

        Click("PauseButton");
        yield return null;
        Assert.IsTrue(controller.IsPaused);
        Click("PADDLE");
        yield return null;
        Assert.IsTrue(controller.IsPaused, "Changing the paddle keeps the menu open.");
        Assert.AreEqual(BrickGame.NarrowPaddle, controller.Game.PaddleWidth);
        Click("PADDLE");
        yield return null; // the menu comes back on the next frame
        Click("PrimaryButton");
        yield return null;
        Assert.IsFalse(controller.IsPaused);

        for (int i = 0; i < BrickGame.StartLives; i++)
        {
            controller.Game.SetBall(new Vector2(90f, 4f), new Vector2(0f, -50f));
            controller.Game.MovePaddle(0f);
            controller.Advance(0.2f);
        }
        Assert.IsTrue(controller.Game.IsOver);
        yield return new WaitForSecondsRealtime(1f);
        Click("PrimaryButton");
        Assert.IsFalse(controller.Game.IsOver);
        yield return null;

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
