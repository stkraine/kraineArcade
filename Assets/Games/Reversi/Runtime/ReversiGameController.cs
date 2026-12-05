using UnityEngine;

public enum ReversiMode { Easy, Smart, TwoPlayers }

/// <summary>
/// Runs Reversi: turns, the computer player and the score, which is the number of games won
/// against the computer. <see cref="ReversiView"/> draws it.
/// </summary>
[RequireComponent(typeof(ReversiView))]
public class ReversiGameController : GameShell
{
    private const string ModeKey = "Reversi.Mode";
    private const float ThinkSeconds = 0.9f; // long enough to see what the last move turned over

    public ReversiBoard Board { get; private set; }
    /// <summary>The cell played last, or -1.</summary>
    public int LastMove { get; private set; }

    public ReversiMode Mode
    {
        get => (ReversiMode)Mathf.Clamp(PlayerPrefs.GetInt(ModeKey, 0), 0, 2);
        private set => PlayerPrefs.SetInt(ModeKey, (int)value);
    }

    /// <summary>The person is always player 1 and goes first against the computer.</summary>
    public bool IsComputerTurn => Mode != ReversiMode.TwoPlayers && Board.Current == 2 && !Board.IsOver;

    public override string GameId => ReversiEntry.Id;
    public override int CurrentScore => _wonBefore + (Mode != ReversiMode.TwoPlayers && Board.Winner == 1 ? 1 : 0);
    public override bool IsOver => Board != null && Board.IsOver;

    private readonly System.Random _random = new System.Random();
    private ReversiView _view;
    private int _wonBefore;
    private float _thinking;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<ReversiView>();
        _view.Build(this);
        Restart();
    }

    public void Restart()
    {
        Board = new ReversiBoard();
        LastMove = -1;
        _wonBefore = BestScores.Get(GameId);
        _thinking = 0f;
        BeginRun();
        _view.OnRestart();
    }

    public void NextMode()
    {
        Mode = (ReversiMode)(((int)Mode + 1) % 3);
        Restart();
        // Stay in the menu so the other choices can be tapped through.
        SetPaused(true);
    }

    /// <summary>A person's tap on a cell; ignored while the computer is thinking.</summary>
    public void Choose(int cell)
    {
        if (IsPaused || IsComputerTurn) return;
        Play(cell);
    }

    private void Play(int cell)
    {
        var flips = Board.Flips(cell);
        if (!Board.Play(cell)) return;
        LastMove = cell;
        _thinking = 0f;
        _view.OnPlay(cell, flips);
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
                Play(ReversiOpponent.Choose(Board, Mode == ReversiMode.Smart, _random));
        }

        _view.Render();
    }
}
