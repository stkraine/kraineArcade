using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MarbleFlowTests
{
    private int _best;

    [SetUp]
    public void Save()
    {
        _best = BestScores.Get("MarbleMaze");
        PlayerPrefs.DeleteKey(BestScores.Key("MarbleMaze"));
    }

    [TearDown]
    public void Restore() => PlayerPrefs.SetInt(BestScores.Key("MarbleMaze"), _best);

    [UnityTest]
    public IEnumerator RollReachTheGoalFallThreeTimesPlayAgainAndQuit()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayMarbleMazeButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<MarbleGameController>();
        Assert.AreEqual(1, controller.Level);

        Click("PauseButton");
        yield return null;
        Assert.IsTrue(controller.IsPaused);
        Click("PrimaryButton"); // KEEP GOING
        yield return null;

        // Dropping the marble at the goal clears the level.
        controller.World.Place(controller.World.GoalCentre);
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(MarblePhase.Reached, controller.Phase);
        Assert.AreEqual(1, controller.Cleared);
        yield return new WaitForSeconds(1.3f);
        Assert.AreEqual(2, controller.Level);
        Assert.AreEqual(MarblePhase.Rolling, controller.Phase);

        // Fall in a hole three times.
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(MarblePhase.Rolling, controller.Phase, "life " + i);
            var hole = controller.World.Holes().First();
            controller.World.Place(new Vector2(hole.x + 0.5f, hole.y + 0.5f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(MarblePhase.Fell, controller.Phase);
            yield return new WaitForSeconds(1.3f);
        }
        Assert.IsTrue(controller.IsOver);
        yield return new WaitForSecondsRealtime(2.5f);
        Click("PrimaryButton"); // PLAY AGAIN
        yield return null;
        Assert.IsFalse(controller.IsOver);
        Assert.AreEqual(3, controller.Lives);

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
