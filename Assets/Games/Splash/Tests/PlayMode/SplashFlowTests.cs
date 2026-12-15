using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SplashFlowTests
{
    private int _best;

    [SetUp]
    public void Save()
    {
        _best = BestScores.Get("SplashCarts");
        PlayerPrefs.DeleteKey(BestScores.Key("SplashCarts"));
    }

    [TearDown]
    public void Restore() => PlayerPrefs.SetInt(BestScores.Key("SplashCarts"), _best);

    [UnityTest]
    public IEnumerator ThrowClearHitThreeTimesPlayAgainAndQuit()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlaySplashCartsButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<SplashGameController>();
        Assert.AreEqual(1, controller.Stage);

        // THROW reacts as soon as a finger touches it.
        Object.FindObjectsByType<TouchDown>().First(t => t.name == "FireButton").Pressed();
        Assert.AreEqual(1, controller.World.PlayerShots, "THROW fires out of the turret.");

        Click("PauseButton");
        yield return null;
        Assert.IsTrue(controller.IsPaused);
        Click("PrimaryButton"); // KEEP GOING
        yield return null;

        // Soak the only opponent: the stage is cleared, then the next one starts.
        var enemy = controller.World.Enemies[0];
        controller.World.AddShot(enemy.Position + new Vector2(0f, 0.7f), new Vector2(0f, -5f), true);
        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(SplashPhase.Cleared, controller.Phase);
        Assert.AreEqual(1, controller.StagesCleared);
        yield return new WaitForSeconds(1.8f);
        Assert.AreEqual(2, controller.Stage);
        Assert.AreEqual(SplashPhase.Playing, controller.Phase);

        // Lose every heart.
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(SplashPhase.Playing, controller.Phase, "heart " + i);
            controller.World.AddShot(controller.World.Player.Position + new Vector2(0f, -0.3f), new Vector2(0f, 4f), false);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(SplashPhase.Lost, controller.Phase);
            yield return new WaitForSeconds(1.8f);
        }
        Assert.IsTrue(controller.IsOver);
        yield return new WaitForSecondsRealtime(1.8f);
        Click("PrimaryButton"); // PLAY AGAIN
        yield return null;
        Assert.IsFalse(controller.IsOver);
        Assert.AreEqual(3, controller.Hearts);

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
        Click("PlaySplashCartsButton");
        yield return null;
        yield return null;
        var pad = Object.FindAnyObjectByType<StickPad>();
        var corners = new Vector3[4];
        ((RectTransform)pad.transform).GetWorldCorners(corners); // bottom-left, top-left, top-right, bottom-right
        var centre = (corners[0] + corners[2]) / 2f;

        Touch(pad.gameObject, centre);
        Assert.AreEqual(0f, pad.Value.magnitude, 0.05f, "the middle of the pad is no push");
        Touch(pad.gameObject, Vector3.Lerp(centre, (corners[2] + corners[3]) / 2f, 0.8f));
        Assert.Greater(pad.Value.x, 0.7f, "near the right edge pushes right");
        Assert.AreEqual(0f, pad.Value.y, 0.1f);
        Touch(pad.gameObject, Vector3.Lerp(centre, (corners[1] + corners[2]) / 2f, 0.8f));
        Assert.Less(pad.Value.y, -0.7f, "near the top pushes up the screen");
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
