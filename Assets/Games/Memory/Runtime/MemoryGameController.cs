using System;
using UnityEngine;

/// <summary>Runs memory matching: taps, timing and best score. <see cref="MemoryView"/> draws it.</summary>
[RequireComponent(typeof(MemoryView))]
public class MemoryGameController : GameShell
{
    private const string PairsKey = "Memory.Pairs";
    private const float MismatchSeconds = 1.2f;

    public MemoryGame Game { get; private set; }

    public int Pairs
    {
        get
        {
            int saved = PlayerPrefs.GetInt(PairsKey, MemoryGame.PairChoices[0]);
            return Array.IndexOf(MemoryGame.PairChoices, saved) >= 0 ? saved : MemoryGame.PairChoices[0];
        }
        private set => PlayerPrefs.SetInt(PairsKey, value);
    }

    // Each board size keeps its own best. The smallest uses the plain Id, which the home card shows.
    public static string ScoreId(int pairs) =>
        pairs == MemoryGame.PairChoices[0] ? MemoryEntry.Id : MemoryEntry.Id + "." + pairs;

    public override string GameId => ScoreId(Game.Pairs);
    public override int CurrentScore => Game.Moves;
    public override bool IsOver => Game != null && Game.IsWon;
    public override bool LowerScoreIsBetter => true;

    private MemoryView _view;
    private float _mismatchAge;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<MemoryView>();
        _view.Build(this);
        Restart();
    }

    public void Restart()
    {
        Game = new MemoryGame(Pairs);
        BeginRun();
        _view.OnRestart();
    }

    public void NextPairs()
    {
        int index = Array.IndexOf(MemoryGame.PairChoices, Pairs);
        Pairs = MemoryGame.PairChoices[(index + 1) % MemoryGame.PairChoices.Length];
        Restart();
        // Stay in the menu so the other sizes can be tapped through.
        SetPaused(true);
    }

    public void Tap(int card)
    {
        if (IsPaused || IsOver) return;
        var result = Game.Flip(card);
        if (result == FlipResult.Ignored) return;
        _mismatchAge = 0f;
        if (result == FlipResult.Match) ArcadeFeedback.Play(UiCue.LineClear);
        if (result == FlipResult.Won) ArcadeFeedback.Play(UiCue.GameOver);
        // Record the win at once, in case the app is closed before the next frame.
        TrackScore();
    }

    private void Update()
    {
        UpdateShell();

        if (!IsPaused && Game.HasMismatch)
        {
            _mismatchAge += Time.deltaTime;
            if (_mismatchAge >= MismatchSeconds) Game.HideMismatch();
        }

        _view.Render();
    }
}
