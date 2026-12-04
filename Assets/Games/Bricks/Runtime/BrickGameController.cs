using UnityEngine;

/// <summary>Runs Brick Breaker: input, timing and best score. <see cref="BrickView"/> draws it.</summary>
[RequireComponent(typeof(BrickView))]
public class BrickGameController : GameShell
{
    private const string NarrowKey = "Bricks.NarrowPaddle";
    private const float KeySpeed = 90f;
    private const float MaxFrame = 1f / 30f; // a hitch slows the ball rather than making it jump

    public BrickGame Game { get; private set; }

    /// <summary>Off by default: the paddle starts wide.</summary>
    public bool Narrow
    {
        get => PlayerPrefs.GetInt(NarrowKey, 0) == 1;
        set => PlayerPrefs.SetInt(NarrowKey, value ? 1 : 0);
    }

    // Each paddle size keeps its own best score.
    public override string GameId => Game != null && Game.PaddleWidth < BrickGame.WidePaddle ? "Bricks.Narrow" : "Bricks";
    public override int CurrentScore => Game.Score;
    public override bool IsOver => Game != null && Game.IsOver;

    private BrickView _view;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<BrickView>();
        _view.Build(this);
        Restart();
    }

    public void Restart()
    {
        Game = new BrickGame(!Narrow);
        BeginRun();
        _view.OnRestart();
    }

    public void MovePaddle(float x)
    {
        if (!IsPaused) Game.MovePaddle(x);
    }

    public void Launch()
    {
        if (!IsPaused) Game.Launch();
    }

    private void Update()
    {
        UpdateShell();

        if (!IsPaused && !Game.IsOver)
        {
            float move = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            if (move != 0) MovePaddle(Game.PaddleX + move * KeySpeed * Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.Space)) Launch();
            Advance(Mathf.Min(Time.deltaTime, MaxFrame));
        }

        TrackScore();
        _view.Render();
    }

    public void Advance(float seconds) => _view.OnEvent(Game.Step(seconds));
}
