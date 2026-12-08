using UnityEngine;

public enum SplashPhase { Playing, Cleared, Lost }

/// <summary>
/// Runs Splash Carts: stages, hearts, input and the score, which is the number of stages cleared.
/// <see cref="SplashView"/> draws it.
/// </summary>
[RequireComponent(typeof(SplashView))]
public class SplashGameController : GameShell
{
    private const int StartHearts = 3, MaxHearts = 5, HeartEvery = 4;
    private const float PauseBetween = 1.5f;

    public SplashWorld World { get; private set; }
    public SplashPhase Phase { get; private set; }
    public int Stage { get; private set; }
    public int Hearts { get; private set; }
    public int StagesCleared { get; private set; }

    public override string GameId => SplashEntry.Id;
    public override int CurrentScore => StagesCleared;
    public override bool IsOver => _over;

    private readonly System.Random _random = new System.Random();
    private SplashView _view;
    private float _timer;
    private bool _over;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<SplashView>();
        _view.Build(this);
        Restart();
    }

    public void Restart()
    {
        Stage = 1;
        Hearts = StartHearts;
        StagesCleared = 0;
        _over = false;
        BeginRun();
        LoadStage();
        _view.OnRestart();
    }

    private void LoadStage()
    {
        World = new SplashWorld(SplashStages.Layout(Stage), _random);
        Phase = SplashPhase.Playing;
        _timer = 0f;
        _view.OnStage();
    }

    /// <summary>A tap on the field, in field units.</summary>
    public void Throw(Vector2 target)
    {
        if (IsPaused || Phase != SplashPhase.Playing) return;
        World.Throw(target);
    }

    /// <summary>The THROW button: straight out of the turret.</summary>
    public void Fire()
    {
        if (IsPaused || Phase != SplashPhase.Playing) return;
        World.ThrowAhead();
    }

    private void Update()
    {
        UpdateShell();

        if (!IsPaused && !_over)
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);
            if (Phase == SplashPhase.Playing)
            {
                var move = _view.StickValue + KeyboardMove();
                World.MovePlayer(move, dt);
                if (Input.GetKeyDown(KeyCode.Space)) Fire();
                World.Step(dt);
                Handle(World.Events);
            }
            else
            {
                _timer += dt;
                if (_timer >= PauseBetween) Next();
            }
        }

        TrackScore();
        _view.Render();
    }

    private static Vector2 KeyboardMove()
    {
        float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                  - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        float y = (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0)
                  - (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0);
        return new Vector2(x, y);
    }

    private void Handle(System.Collections.Generic.List<SplashEvent> events)
    {
        foreach (var e in events)
        {
            _view.OnEvent(e);
            if (e.Type == SplashEventType.Cleared)
            {
                StagesCleared++;
                Phase = SplashPhase.Cleared;
                _timer = 0f;
                ArcadeFeedback.Play(UiCue.LevelUp);
                // Record progress at once, in case the app is closed before the next frame.
                TrackScore();
            }
            else if (e.Type == SplashEventType.PlayerHit)
            {
                Hearts--;
                Phase = SplashPhase.Lost;
                _timer = 0f;
                ArcadeFeedback.Play(UiCue.Lock);
            }
        }
        events.Clear();
    }

    private void Next()
    {
        if (Phase == SplashPhase.Cleared)
        {
            Stage++;
            // A new heart every few stages, up to a limit.
            if ((Stage - 1) % HeartEvery == 0 && Hearts < MaxHearts) Hearts++;
            LoadStage();
        }
        else if (Hearts <= 0)
        {
            _over = true;
            ArcadeFeedback.Play(UiCue.GameOver);
            TrackScore();
        }
        else LoadStage(); // try the same stage again
    }
}
