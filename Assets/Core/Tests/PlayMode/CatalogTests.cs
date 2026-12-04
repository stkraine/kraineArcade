using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>Checks every registered game, so new games are covered without new test code.</summary>
public class CatalogTests
{
    [Test]
    public void RegistrationsAreValid()
    {
        CollectionAssert.IsEmpty(GameCatalog.RegistrationErrors);
        CollectionAssert.IsNotEmpty(GameCatalog.All);
    }

    [UnityTest]
    public IEnumerator CardsStayOnScreenWithoutOverlapping()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        var cards = GameCatalog.All.Select(g => (RectTransform)Object.FindObjectsByType<Button>()
            .First(b => b.name == "Play" + g.Id + "Button").transform).ToArray();
        // Cards are placed by their top-left corner; y grows downwards from the top of the list.
        var areas = cards.Select(c => new Rect(c.anchoredPosition.x, -c.anchoredPosition.y,
            c.sizeDelta.x, c.sizeDelta.y)).ToArray();
        for (int i = 0; i < areas.Length; i++)
        {
            Assert.GreaterOrEqual(areas[i].xMin, 0f, cards[i].name);
            Assert.LessOrEqual(areas[i].xMax, UiFactory.Width, cards[i].name);
            for (int j = i + 1; j < areas.Length; j++)
                Assert.IsFalse(areas[i].Overlaps(areas[j]), cards[i].name + " and " + cards[j].name);
        }
    }

    [UnityTest]
    public IEnumerator EveryGameOpensFromItsCard()
    {
        foreach (var game in GameCatalog.All.ToArray())
        {
            SceneManager.LoadScene(SceneNames.Home);
            yield return null;
            yield return null;
            Object.FindObjectsByType<Button>().First(b => b.name == "Play" + game.Id + "Button").onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(SceneNames.Game, SceneManager.GetActiveScene().name, game.Id);
            Assert.IsNotNull(Object.FindAnyObjectByType<GameShell>(), game.Id + " did not start a GameShell.");
        }
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
    }

    [UnityTest]
    public IEnumerator GameSceneWithoutASelectionReturnsHome()
    {
        // Clear() runs only on entering Play mode, so reset the selection the same way here.
        typeof(GameHost).GetMethod("Clear", System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Static).Invoke(null, null);
        SceneManager.LoadScene(SceneNames.Game);
        yield return null;
        yield return null;
        yield return null;
        Assert.AreEqual(SceneNames.Home, SceneManager.GetActiveScene().name);
    }
}
