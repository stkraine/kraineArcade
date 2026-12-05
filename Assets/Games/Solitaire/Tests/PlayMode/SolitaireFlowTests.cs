using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SolitaireFlowTests
{
    private int _draw, _won;

    [SetUp]
    public void Save()
    {
        _draw = PlayerPrefs.GetInt("Solitaire.DrawThree", 0);
        _won = BestScores.Get("Solitaire");
        PlayerPrefs.SetInt("Solitaire.DrawThree", 0);
        PlayerPrefs.DeleteKey(BestScores.Key("Solitaire"));
    }

    [TearDown]
    public void Restore()
    {
        PlayerPrefs.SetInt("Solitaire.DrawThree", _draw);
        PlayerPrefs.SetInt(BestScores.Key("Solitaire"), _won);
    }

    [UnityTest]
    public IEnumerator DrawUndoChangeDealFinishAndPlayAgain()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlaySolitaireButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<SolitaireGameController>();

        Click("Card" + controller.Game.Pile(Klondike.Stock).Last());
        Assert.AreEqual(1, controller.Game.Pile(Klondike.Waste).Count);
        yield return null;
        Click("UndoButton");
        Assert.AreEqual(0, controller.Game.Pile(Klondike.Waste).Count);

        Click("PauseButton");
        yield return null;
        Click("DrawChoice");
        yield return null;
        Assert.AreEqual(3, controller.Game.DrawCount);
        Assert.IsTrue(controller.IsPaused);
        Click("PrimaryButton"); // KEEP GOING
        yield return null;

        // Nearly won: only the king of spades is left, on a column.
        var piles = new Dictionary<int, int[]> { { Klondike.FirstColumn, new[] { 12 } } };
        for (int suit = 0; suit < 4; suit++)
            piles[Klondike.FirstFoundation + suit] =
                Enumerable.Range(suit * 13, suit == 0 ? 12 : 13).ToArray();
        controller.Begin(new Klondike(piles));
        yield return null;
        // Tapping a card twice sends it where it belongs.
        Click("Card12");
        Click("Card12");
        Assert.IsTrue(controller.IsOver);
        Assert.AreEqual(1, BestScores.Get("Solitaire"));

        yield return new WaitForSecondsRealtime(1.8f);
        Click("PrimaryButton"); // PLAY AGAIN
        yield return null;
        Assert.IsFalse(controller.IsOver);
    }

    private static void Click(string name)
    {
        var button = Object.FindObjectsByType<Button>().First(b => b.name == name);
        Assert.IsTrue(button.interactable, name);
        button.onClick.Invoke();
    }
}
