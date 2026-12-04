using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>The single object in the Game scene: it starts whichever game was picked.</summary>
public class GameHost : MonoBehaviour
{
    private static GameInfo _selected;

    /// <summary>Opens the Game scene and starts this game in it.</summary>
    public static void Play(GameInfo game)
    {
        _selected = game;
        SceneManager.LoadScene(SceneNames.Game);
    }

    private void Awake()
    {
        // Nothing is selected if the Game scene is opened directly in the editor.
        if (_selected == null) SceneManager.LoadScene(SceneNames.Home);
        else _selected.Launch(gameObject);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Clear() => _selected = null;
}
