using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class FreeCellFlowTests
{
    private int _won;

    [SetUp]
    public void Save()
    {
        _won = BestScores.Get("FreeCell");
        PlayerPrefs.DeleteKey(BestScores.Key("FreeCell"));
    }

    [TearDown]
    public void Restore() => PlayerPrefs.SetInt(BestScores.Key("FreeCell"), _won);

    [UnityTest]
    public IEnumerator MoveUndoNewDealFinishAndPlayAgain()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlayFreeCellButton");
        yield return null;
        yield return null;
        var controller = Object.FindAnyObjectByType<FreeCellGameController>();

        // Pick up the top card of the first column and put it in a free cell.
        var column = controller.Game.Pile(FreeCellGame.FirstColumn);
        int top = column[column.Count - 1];
        Click("Card" + top);
        Assert.AreEqual(FreeCellGame.FirstColumn, controller.SelectedPile);
        Click("Pile0");
        Assert.AreEqual(top, controller.Game.Pile(0)[0]);
        yield return null;
        Click("UndoButton");
        Assert.AreEqual(0, controller.Game.Pile(0).Count);

        Click("PauseButton");
        yield return null;
        Click("NewDeal");
        yield return null;
        Assert.IsTrue(controller.IsPaused);
        Click("PrimaryButton"); // KEEP GOING
        yield return null;

        // Nearly won: only the king of spades is left, in a column.
        var piles = new Dictionary<int, int[]> { { FreeCellGame.FirstColumn, new[] { 12 } } };
        for (int suit = 0; suit < 4; suit++)
            piles[FreeCellGame.FirstFoundation + suit] = Enumerable.Range(suit * 13, suit == 0 ? 12 : 13).ToArray();
        controller.Begin(new FreeCellGame(piles));
        yield return null;
        // Tapping a card twice sends it where it belongs.
        Click("Card12");
        Click("Card12");
        Assert.IsTrue(controller.IsOver);
        Assert.AreEqual(1, BestScores.Get("FreeCell"));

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
