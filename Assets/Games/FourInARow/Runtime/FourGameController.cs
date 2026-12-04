using UnityEngine;

public enum FourMode { Easy, Smart, TwoPlayers }

/// <summary>
/// Runs Four in a Row: turns, the computer player and the score, which is the number of games won
/// against the computer. <see cref="FourView"/> draws it.
/// </summary>
[RequireComponent(typeof(FourView))]
public class FourGameController : GameShell
{
    private const string ModeKey = "FourInARow.Mode";
    private const float ThinkSeconds = 0.7f;

    public FourBoard Board { get; private set; }

    public FourMode Mode
    {
        get => (FourMode)Mathf.Clamp(PlayerPrefs.GetInt(ModeKey, 0), 0, 2);
        private set => PlayerPrefs.SetInt(ModeKey, (int)value);
    }

    /// <summary>The person is always player 1 and goes first against the computer.</summary>
    public bool IsComputerTurn => Mode != FourMode.TwoPlayers && Board.Current == 2 && !Board.IsOver;

    public override string GameId => FourEntry.Id;
    public override int CurrentScore => _wonBefore + (PersonBeatComputer ? 1 : 0);
    public override bool IsOver => Board != null && Board.IsOver;

    private bool PersonBeatComputer => Mode != FourMode.TwoPlayers && Board.Winner == 1;

    private readonly System.Random _random = new System.Random();
    private FourView _view;
    private int _wonBefore;
    private float _thinking;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<FourView>();
        _view.Build(this);
        Restart();
    }

    public void Restart()
    {
        Board = new FourBoard();
        _wonBefore = BestScores.Get(GameId);
        _thinking = 0f;
        BeginRun();
        _view.OnRestart();
    }

    public void NextMode()
    {
        Mode = (FourMode)(((int)Mode + 1) % 3);
        Restart();
        // Stay in the menu so the other choices can be tapped through.
        SetPaused(true);
    }

    /// <summary>A person's tap on a column; ignored while the computer is thinking.</summary>
    public void Choose(int column)
    {
        if (IsPaused || IsComputerTurn) return;
        Play(column);
    }

    private void Play(int column)
    {
        if (!Board.Drop(column)) return;
        _thinking = 0f;
        _view.OnDrop(column);
        ArcadeFeedback.Play(Board.IsOver ? UiCue.GameOver : UiCue.Lock);
        // Record a win at once, in case the app is closed before the next frame.
        TrackScore();
    }

    private void Update()
    {
        UpdateShell();

        if (!IsPaused && IsComputerTurn)
        {
            _thinking += Time.deltaTime;
            if (_thinking >= ThinkSeconds)
                Play(FourOpponent.Choose(Board, Mode == FourMode.Smart, _random));
        }

        _view.Render();
    }
}
