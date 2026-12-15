using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class BalloonFlowTests
{
    private int _best;

    [SetUp]
    public void Save()
    {
        _best = BestScores.Get("BalloonFloat");
        PlayerPrefs.DeleteKey(BestScores.Key("BalloonFloat"));
    }

    [TearDown]
    public void Restore() => PlayerPrefs.SetInt(BestScores.Key("BalloonFloat"), _best);

    [UnityTest]
    public IEnumerator FloatCollectGetBonkedPopPlayAgainAndQuit()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayBalloonFloatButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<BalloonGameController>();
        controller.World.Clear();

        float start = controller.World.Height;
        yield return new WaitForSeconds(0.5f);
        Assert.Greater(controller.World.Height, start, "it rises by itself");

        // A star is picked up and scored.
        var world = controller.World;
        world.AddStar(new Vector2(world.X, world.Height + 0.6f));
        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(1, world.Stars);
        Assert.GreaterOrEqual(controller.CurrentScore, 10);

        Click("PauseButton");
        yield return null;
        Assert.IsTrue(controller.IsPaused);
        float held = world.Height;
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(held, world.Height, 0.001f, "nothing moves while paused");
        Click("PrimaryButton"); // KEEP GOING
        yield return null;

        // Three bonks end the flight.
        for (int i = 0; i < 3; i++)
        {
            Assert.IsFalse(controller.IsOver, "bonk " + i);
            world.Clear();
            world.AddBird(new Vector2(world.X, world.Height + 0.3f), 0f);
            yield return new WaitForSeconds(0.2f);
            if (i < 2) yield return new WaitForSeconds(1.8f);
        }
        Assert.IsTrue(controller.IsOver);
        Assert.AreEqual(0, world.Lives);
        yield return new WaitForSecondsRealtime(2.5f);
        Click("PrimaryButton"); // PLAY AGAIN
        yield return null;
        Assert.IsFalse(controller.IsOver);
        Assert.AreEqual(3, controller.World.Lives);

        Click("PauseButton");
        yield return null;
        Click("MainMenuButton");
        yield return null;
        yield return null;
        Assert.AreEqual(SceneNames.Home, SceneManager.GetActiveScene().name);
    }

    [UnityTest]
    public IEnumerator TouchingTheStripWhereItIsDrawnReadsAsTheMiddleAndTheSides()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayBalloonFloatButton");
        yield return null;
        yield return null;
        var strip = Object.FindAnyObjectByType<SteerStrip>(FindObjectsInactive.Include);
        var corners = new Vector3[4];
        ((RectTransform)strip.transform).GetWorldCorners(corners);
        var centre = (corners[0] + corners[2]) / 2f;

        Touch(strip.gameObject, centre);
        Assert.AreEqual(0f, strip.Value, 0.05f, "the middle of the strip is straight up");
        Touch(strip.gameObject, Vector3.Lerp(centre, (corners[2] + corners[3]) / 2f, 0.8f));
        Assert.Greater(strip.Value, 0.7f, "the right side steers right");
        Touch(strip.gameObject, Vector3.Lerp(centre, (corners[0] + corners[1]) / 2f, 0.8f));
        Assert.Less(strip.Value, -0.7f, "the left side steers left");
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
