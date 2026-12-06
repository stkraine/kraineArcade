using UnityEngine;

public enum CheckersMode { Easy, Smart, TwoPlayers }

/// <summary>
/// Runs Checkers: selecting and moving pieces, the computer player and the score, which is the number
/// of games won against the computer. <see cref="CheckersView"/> draws it.
/// </summary>
[RequireComponent(typeof(CheckersView))]
public class CheckersGameController : GameShell
{
    private const string ModeKey = "Checkers.Mode";
    private const float ThinkSeconds = 0.8f; // long enough to see each step

    public CheckersBoard Board { get; private set; }
    public int Selected { get; private set; } = -1;
    /// <summary>The cells the last step went from and to, or -1.</summary>
    public int LastFrom { get; private set; } = -1;
    public int LastTo { get; private set; } = -1;

    public CheckersMode Mode
    {
        get => (CheckersMode)Mathf.Clamp(PlayerPrefs.GetInt(ModeKey, 0), 0, 2);
        private set => PlayerPrefs.SetInt(ModeKey, (int)value);
    }

    /// <summary>The person is always player 1 and goes first against the computer.</summary>
    public bool IsComputerTurn => Mode != CheckersMode.TwoPlayers && Board.Current == 2 && !Board.IsOver;

    public override string GameId => CheckersEntry.Id;
    public override int CurrentScore => _wonBefore + (Mode != CheckersMode.TwoPlayers && Board.Winner == 1 ? 1 : 0);
    public override bool IsOver => Board != null && Board.IsOver;

    private readonly System.Random _random = new System.Random();
    private CheckersView _view;
    private int _wonBefore;
    private float _thinking;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<CheckersView>();
        _view.Build(this);
        Restart();
    }

    public void Restart() => Begin(new CheckersBoard());

    /// <summary>Starts from a given position; also used by tests.</summary>
    public void Begin(CheckersBoard board)
    {
        Board = board;
        Selected = LastFrom = LastTo = -1;
        _wonBefore = BestScores.Get(GameId);
        _thinking = 0f;
        BeginRun();
        _view.OnRestart();
    }

    public void NextMode()
    {
        Mode = (CheckersMode)(((int)Mode + 1) % 3);
        Restart();
        // Stay in the menu so the other choices can be tapped through.
        SetPaused(true);
    }

    /// <summary>A person's tap on a cell: pick up a piece, or put the picked-up piece down.</summary>
    public void Choose(int cell)
    {
        if (IsPaused || IsComputerTurn || Board.IsOver) return;
        var steps = Board.Steps();
        if (Selected >= 0 && steps.Exists(s => s.From == Selected && s.To == cell))
        {
            Play(Board.Steps().Find(s => s.From == Selected && s.To == cell));
            return;
        }
        // In the middle of a run of jumps, only that piece can be used.
        Selected = steps.Exists(s => s.From == cell) ? cell : (Board.ChainFrom >= 0 ? Board.ChainFrom : -1);
    }

    private void Play(CheckersStep step)
    {
        Board.Play(step);
        LastFrom = step.From;
        LastTo = step.To;
        // Keep the piece picked up while it still has to jump.
        Selected = Board.ChainFrom;
        _thinking = 0f;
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
                Play(CheckersOpponent.Choose(Board, Mode == CheckersMode.Smart, _random));
        }

        _view.Render();
    }
}
