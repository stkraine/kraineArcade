using System;
using UnityEngine;

/// <summary>Runs Number Slide: taps, board size and best score. <see cref="SlideView"/> draws it.</summary>
[RequireComponent(typeof(SlideView))]
public class SlideGameController : GameShell
{
    private const string SizeKey = "Slide.Size";
    public static readonly int[] Sizes = { 3, 4, 5 };

    public SlideBoard Board { get; private set; }

    public int Size
    {
        get
        {
            int saved = PlayerPrefs.GetInt(SizeKey, Sizes[0]);
            return Array.IndexOf(Sizes, saved) >= 0 ? saved : Sizes[0];
        }
        private set => PlayerPrefs.SetInt(SizeKey, value);
    }

    // Each size keeps its own best. The smallest uses the plain Id, which the home card shows.
    public static string ScoreId(int size) => size == Sizes[0] ? SlideEntry.Id : SlideEntry.Id + "." + size;

    public override string GameId => ScoreId(Board.Size);
    public override int CurrentScore => Board.Moves;
    public override bool IsOver => Board != null && Board.IsSolved;
    public override bool LowerScoreIsBetter => true;

    private SlideView _view;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<SlideView>();
        _view.Build(this);
        Restart();
    }

    public void Restart() => Start(SlideBoard.Shuffled(Size));

    /// <summary>Plays a particular board; tests use this to start nearly solved.</summary>
    public void Start(SlideBoard board)
    {
        Board = board;
        BeginRun();
        _view.OnRestart();
    }

    public void NextSize()
    {
        Size = Sizes[(Array.IndexOf(Sizes, Size) + 1) % Sizes.Length];
        Restart();
        // Stay in the menu so the other sizes can be tapped through.
        SetPaused(true);
    }

    public void Tap(int cell)
    {
        if (IsPaused || !Board.Tap(cell)) return;
        ArcadeFeedback.Play(IsOver ? UiCue.GameOver : UiCue.Lock);
        // Record a win at once, in case the app is closed before the next frame.
        TrackScore();
    }

    private void Update()
    {
        UpdateShell();
        _view.Render();
    }
}
