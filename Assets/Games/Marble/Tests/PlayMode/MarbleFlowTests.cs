using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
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

    [UnityTest]
    public IEnumerator TouchingThePadWhereItIsDrawnReadsAsTheMiddleAndTheEdges()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayMarbleMazeButton");
        yield return null;
        yield return null;
        var pad = Object.FindAnyObjectByType<TiltPad>(FindObjectsInactive.Include);
        var corners = new Vector3[4];
        ((RectTransform)pad.transform).GetWorldCorners(corners);
        var centre = (corners[0] + corners[2]) / 2f;

        Touch(pad.gameObject, centre);
        Assert.AreEqual(0f, pad.Value.magnitude, 0.05f, "the middle of the pad is no tilt");
        Touch(pad.gameObject, Vector3.Lerp(centre, (corners[2] + corners[3]) / 2f, 0.8f));
        Assert.Greater(pad.Value.x, 0.7f, "near the right edge tilts right");
        Touch(pad.gameObject, Vector3.Lerp(centre, (corners[0] + corners[3]) / 2f, 0.8f));
        Assert.Greater(pad.Value.y, 0.7f, "near the bottom tilts down the screen");
    }

    private static void Touch(GameObject target, Vector3 screenPoint)
    {
        var data = new PointerEventData(EventSystem.current) { position = screenPoint };
        ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler);
    }

    private static void Click(string name)
    {
        var button = Object.FindObjectsByType<Button>().First(b => b.name == name);
        Assert.IsTrue(button.interactable, name);
        button.onClick.Invoke();
    }
}
