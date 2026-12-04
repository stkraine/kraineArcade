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
