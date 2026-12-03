using UnityEngine;

/// <summary>Runs Snake: input, timing, pause and best score. <see cref="SnakeView"/> draws it.</summary>
[RequireComponent(typeof(SnakeView))]
public class SnakeGameController : GameShell
{
    private const string GentleKey = "Snake.Gentle";

    public SnakeGame Game { get; private set; }
    /// <summary>The snake waits until the player first steers, so nobody is rushed.</summary>
    public bool IsWaiting { get; private set; }
    public bool Won { get; private set; }

    /// <summary>On by default: walls are friendly and the pace is slow.</summary>
    public bool Gentle
    {
        get => PlayerPrefs.GetInt(GentleKey, 1) == 1;
        set => PlayerPrefs.SetInt(GentleKey, value ? 1 : 0);
    }

    // Gentle and wall-bumping runs keep separate best scores.
    public override string GameId => Game != null && !Game.Gentle ? "Snake.Walls" : "Snake";
    public override int CurrentScore => Game.Eaten;
    public override bool IsOver => Game != null && Game.IsOver;

    private SnakeView _view;
    private float _timer;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<SnakeView>();
        _view.Build(this);
        Restart();
    }

    public void Restart()
    {
        Game = new SnakeGame(Gentle);
        IsWaiting = true;
        Won = false;
        _timer = 0f;
        BeginRun();
        _view.OnRestart();
    }

    public void Steer(Vector2Int direction)
    {
        if (IsPaused || Game.IsOver) return;
        // Pointing backwards at the start would do nothing, so keep waiting.
        if (IsWaiting && direction == -Game.Direction) return;
        IsWaiting = false;
        Game.Turn(direction);
    }

    private void Update()
    {
        UpdateShell();

        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Steer(Vector2Int.up);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Steer(Vector2Int.down);
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Steer(Vector2Int.left);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Steer(Vector2Int.right);

        if (!IsPaused && !IsWaiting && !Game.IsOver)
        {
            _timer += Time.deltaTime;
            // At most one step per frame, so a hitch never makes the snake jump.
            if (_timer >= Game.StepSeconds)
            {
                _timer = 0f;
                Advance();
            }
        }

        TrackScore();
        _view.Render();
    }

    public void Advance()
    {
        var result = Game.Step();
        if (result == SnakeStep.Ate || result == SnakeStep.Won) _view.OnAte();
        if (result == SnakeStep.Won) Won = true;
    }
}
