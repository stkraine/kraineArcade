using UnityEngine;

/// <summary>Runs Merge Garden: swipes, undo and best score. <see cref="MergeView"/> draws it.</summary>
[RequireComponent(typeof(MergeView))]
public class MergeGameController : GameShell
{
    public MergeBoard Board { get; private set; }

    public override string GameId => MergeEntry.Id;
    public override int CurrentScore => Board.Score;
    public override bool IsOver => Board != null && Board.IsOver;

    private readonly System.Random _random = new System.Random();
    private MergeView _view;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<MergeView>();
        _view.Build(this);
        Restart();
    }

    public void Restart() => Begin(new MergeBoard(_random));

    /// <summary>Starts from a given board; also used by tests.</summary>
    public void Begin(MergeBoard board)
    {
        Board = board;
        BeginRun();
        _view.OnRestart();
    }

    public void Swipe(MergeDirection direction)
    {
        if (IsPaused || Board.IsOver) return;
        if (!Board.Move(direction)) return;
        ArcadeFeedback.Play(UiCue.Lock);
        _view.OnMove();
        // Record a score at once, in case the app is closed before the next frame.
        TrackScore();
    }

    public void Undo()
    {
        if (IsPaused || !Board.CanUndo) return;
        Board.Undo();
        _view.OnRestart();
    }

    private void Update()
    {
        UpdateShell();

        if (!IsPaused)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Swipe(MergeDirection.Left);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Swipe(MergeDirection.Right);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Swipe(MergeDirection.Up);
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Swipe(MergeDirection.Down);
        }

        TrackScore();
        _view.Render();
    }
}
