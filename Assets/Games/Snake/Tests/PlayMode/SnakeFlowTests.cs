using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SnakeFlowTests
{
    private int _gentle, _best, _walls;

    [SetUp]
    public void Save()
    {
        _gentle = PlayerPrefs.GetInt("Snake.Gentle", 1);
        _best = BestScores.Get("Snake");
        _walls = BestScores.Get("Snake.Walls");
        PlayerPrefs.SetInt("Snake.Gentle", 0);
    }

    [TearDown]
    public void Restore()
    {
        PlayerPrefs.SetInt("Snake.Gentle", _gentle);
        PlayerPrefs.SetInt(BestScores.Key("Snake"), _best);
        PlayerPrefs.SetInt(BestScores.Key("Snake.Walls"), _walls);
    }

    [UnityTest]
    public IEnumerator HomeToSnake_PlayPauseFinishRestartAndQuit()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlaySnakeButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<SnakeGameController>();
        Assert.IsTrue(controller.IsWaiting, "Snake should wait for the first swipe.");

        controller.Steer(Vector2Int.up);
        Assert.IsFalse(controller.IsWaiting);

        Click("PauseButton");
        yield return null;
        Assert.IsTrue(controller.IsPaused);
        Click("PrimaryButton");
        yield return null;
        Assert.IsFalse(controller.IsPaused);

        for (int i = 0; i < 40 && !controller.Game.IsOver; i++)
            controller.Advance();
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
