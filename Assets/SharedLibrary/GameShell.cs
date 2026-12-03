using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// What every arcade game shares: pause, the Android back button, pausing when the app goes to
/// the background, best-score saving and returning to the menu.
/// </summary>
public abstract class GameShell : MonoBehaviour
{
    public bool IsPaused { get; private set; }
    public int BestScore { get; private set; }
    /// <summary>True once the current run has beaten the best score it started with.</summary>
    public bool IsNewBest { get; private set; }

    public abstract string GameId { get; }
    public abstract int CurrentScore { get; }
    public abstract bool IsOver { get; }

    private int _bestAtStart;

    /// <summary>Call when a run starts.</summary>
    protected void BeginRun()
    {
        IsPaused = false;
        IsNewBest = false;
        BestScore = _bestAtStart = BestScores.Get(GameId);
    }

    public void SetPaused(bool paused) => IsPaused = paused && !IsOver;

    public void QuitToMenu()
    {
        BestScores.Submit(GameId, BestScore);
        SceneManager.LoadScene(SceneNames.Home);
    }

    /// <summary>Handles back/pause keys; call once per frame.</summary>
    protected void UpdateShell()
    {
        // Escape is the Android back button.
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (IsOver) QuitToMenu();
            else SetPaused(!IsPaused);
        }
    }

    protected void TrackScore()
    {
        if (CurrentScore > BestScore) BestScore = CurrentScore;
        IsNewBest = CurrentScore > _bestAtStart;
        if (IsOver) BestScores.Submit(GameId, BestScore);
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (!pauseStatus) return;
        SetPaused(true);
        BestScores.Submit(GameId, BestScore);
    }
}
