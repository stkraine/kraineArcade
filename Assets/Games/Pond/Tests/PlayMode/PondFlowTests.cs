using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class PondFlowTests
{
    private int _best;

    [SetUp]
    public void Save()
    {
        _best = BestScores.Get("PondHop");
        PlayerPrefs.DeleteKey(BestScores.Key("PondHop"));
    }

    [TearDown]
    public void Restore() => PlayerPrefs.SetInt(BestScores.Key("PondHop"), _best);

    [UnityTest]
    public IEnumerator HopCrossLoseEveryLifePlayAgainAndQuit()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayPondHopButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<PondGameController>();
        Assert.AreEqual(1, controller.Level);
        foreach (var lane in controller.World.Lanes) lane.Items.Clear();

        // Hop buttons react as soon as a finger touches them.
        Object.FindObjectsByType<TouchDown>().First(t => t.name == "UpButton").Pressed();
        Assert.AreEqual(9, controller.World.FrogRow);

        Click("PauseButton");
        yield return null;
        Assert.IsTrue(controller.IsPaused);
        controller.Hop(0, -1);
        Assert.AreEqual(9, controller.World.FrogRow, "no hopping while paused");
        Click("PrimaryButton"); // KEEP GOING
        yield return null;

        // Walk across the empty road, then onto a log to the far bank.
        for (int i = 0; i < 4; i++) controller.Hop(0, -1);
        Assert.AreEqual(5, controller.World.FrogRow);
        foreach (var lane in controller.World.Lanes.Where(l => l.Terrain == PondTerrain.Water)) lane.Speed = 0f;
        foreach (var lane in controller.World.Lanes.Where(l => l.Terrain == PondTerrain.Water)) lane.Items.Add(0f);
        foreach (var lane in controller.World.Lanes.Where(l => l.Terrain == PondTerrain.Water)) lane.Items[0] = 3f;
        for (int i = 0; i < 4; i++) controller.Hop(0, -1);
        Assert.AreEqual(PondPhase.Playing, controller.Phase);
        controller.Hop(0, -1);
        Assert.AreEqual(PondPhase.Crossed, controller.Phase);
        Assert.AreEqual(1, controller.Crossings);
        yield return new WaitForSeconds(1.3f);
        Assert.AreEqual(2, controller.Level);
        Assert.AreEqual(PondPhase.Playing, controller.Phase);

        // Lose every life in the river.
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(PondPhase.Playing, controller.Phase, "life " + i);
            foreach (var lane in controller.World.Lanes) lane.Items.Clear();
            for (int hop = 0; hop < 6 && controller.Phase == PondPhase.Playing; hop++) controller.Hop(0, -1);
            Assert.AreEqual(PondPhase.Down, controller.Phase);
            yield return new WaitForSeconds(1.4f);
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
