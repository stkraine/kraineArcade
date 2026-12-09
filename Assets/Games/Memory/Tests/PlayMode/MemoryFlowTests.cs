using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MemoryFlowTests
{
    private int _pairs, _best, _best8;

    [SetUp]
    public void Save()
    {
        _pairs = PlayerPrefs.GetInt("Memory.Pairs", 6);
        _best = BestScores.Get("Memory");
        _best8 = BestScores.Get("Memory.8");
        PlayerPrefs.SetInt("Memory.Pairs", 6);
        PlayerPrefs.DeleteKey(BestScores.Key("Memory"));
        PlayerPrefs.DeleteKey(BestScores.Key("Memory.8"));
    }

    [TearDown]
    public void Restore()
    {
        PlayerPrefs.SetInt("Memory.Pairs", _pairs);
        PlayerPrefs.SetInt(BestScores.Key("Memory"), _best);
        PlayerPrefs.SetInt(BestScores.Key("Memory.8"), _best8);
    }

    [UnityTest]
    public IEnumerator PlayWinAndKeepTheFewestMoves()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayMemoryButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<MemoryGameController>();

        // Every card shows first, and taps wait until they are turned over.
        Assert.IsTrue(controller.IsPreviewing);
        yield return new WaitForSeconds(0.4f); // the flip takes a moment
        Assert.IsTrue(PictureShowing(0));
        controller.Tap(0);
        Assert.AreEqual(CardState.FaceDown, controller.Game.State(0));

        // Pausing hides the cards and holds the look.
        Click("PauseButton");
        yield return new WaitForSecondsRealtime(0.5f);
        Assert.IsFalse(PictureShowing(0));
        Assert.IsTrue(controller.IsPreviewing);
        Click("PrimaryButton"); // KEEP GOING
        yield return new WaitForSeconds(MemoryGameController.PreviewSeconds(6) + 0.5f);
        Assert.IsFalse(controller.IsPreviewing);
        Assert.IsFalse(PictureShowing(0));

        // One wasted move, then quit: an unfinished run must not become the best.
        controller.Tap(0);
        controller.Tap(Enumerable.Range(1, 11).First(i => controller.Game.Picture(i) != controller.Game.Picture(0)));
        Click("PauseButton");
        yield return null;
        Assert.IsTrue(controller.IsPaused);
        Click("MainMenuButton");
        yield return null;
        yield return null;
        Assert.AreEqual(0, BestScores.Get("Memory"));

        Click("PlayMemoryButton");
        yield return null;
        yield return null;
        controller = Object.FindAnyObjectByType<MemoryGameController>();
        Solve(controller);
        Assert.AreEqual(6, BestScores.Get("Memory"));
        Assert.IsTrue(controller.IsNewBest);

        yield return new WaitForSecondsRealtime(1.5f);
        Click("PrimaryButton"); // PLAY AGAIN
        yield return null;
        Assert.AreEqual(0, controller.Game.Moves);

        // Choosing more pairs from the pause screen deals a new board and stays paused.
        Click("PauseButton");
        yield return null;
        Click("PairsChoice");
        yield return null;
        Assert.AreEqual(8, controller.Game.Pairs);
        Assert.AreEqual(0, controller.BestScore);
        Assert.IsTrue(controller.IsPaused);
        Click("PrimaryButton"); // KEEP GOING
        yield return null;
        Solve(controller);
        Assert.AreEqual(8, BestScores.Get("Memory.8"));
        Assert.AreEqual(6, BestScores.Get("Memory"));
    }

    private static void Solve(MemoryGameController controller)
    {
        controller.EndPreview();
        var game = controller.Game;
        foreach (var pair in Enumerable.Range(0, game.CardCount).GroupBy(game.Picture))
            foreach (var card in pair)
                controller.Tap(card);
        Assert.IsTrue(game.IsWon);
    }

    private static bool PictureShowing(int card) =>
        GameObject.Find("Card" + card).GetComponentsInChildren<Image>().Any(i => i.sprite == MemoryArt.Picture(
            Object.FindAnyObjectByType<MemoryGameController>().Game.Picture(card)) && i.enabled);

    private static void Click(string name)
    {
        var button = Object.FindObjectsByType<Button>().First(b => b.name == name);
        Assert.IsTrue(button.interactable, name);
        button.onClick.Invoke();
    }
}
