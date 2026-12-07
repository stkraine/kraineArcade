using System.Collections.Generic;
using UnityEngine;

public enum PondPhase { Playing, Down, Crossed }

/// <summary>
/// Runs Pond Hop: levels, lives, input and the score, which is the number of crossings.
/// <see cref="PondView"/> draws it.
/// </summary>
[RequireComponent(typeof(PondView))]
public class PondGameController : GameShell
{
    private const int StartLives = 3, MaxLives = 5, LifeEvery = 5;
    private const float DownSeconds = 1.0f, CrossedSeconds = 0.9f;

    public PondWorld World { get; private set; }
    public PondPhase Phase { get; private set; }
    public int Level { get; private set; }
    public int Lives { get; private set; }
    public int Crossings { get; private set; }

    public override string GameId => PondEntry.Id;
    public override int CurrentScore => Crossings;
    public override bool IsOver => _over;

    private readonly System.Random _random = new System.Random();
    private PondView _view;
    private float _timer;
    private bool _over;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<PondView>();
        _view.Build(this);
        Restart();
    }

    public void Restart()
    {
        Level = 1;
        Lives = StartLives;
        Crossings = 0;
        _over = false;
        BeginRun();
        LoadLevel();
        _view.OnRestart();
    }

    private void LoadLevel()
    {
        World = new PondWorld(Level, _random);
        Phase = PondPhase.Playing;
        _timer = 0f;
        _view.OnLevel();
    }

    /// <summary>One hop: dx right, dy down.</summary>
    public void Hop(int dx, int dy)
    {
        if (IsPaused || _over || Phase != PondPhase.Playing) return;
        World.Hop(dx, dy);
        Handle(World.Events);
    }

    private void Update()
    {
        UpdateShell();

        if (!IsPaused && !_over)
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);
            if (Phase == PondPhase.Playing)
            {
                ReadKeys();
                World.Step(dt);
                Handle(World.Events);
            }
            else
            {
                // The cars keep driving while the frog recovers.
                if (Phase == PondPhase.Down) World.Step(dt);
                _timer += dt;
                if (_timer >= (Phase == PondPhase.Down ? DownSeconds : CrossedSeconds)) Next();
            }
        }

        TrackScore();
        _view.Render();
    }

    private void ReadKeys()
    {
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Hop(0, -1);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Hop(0, 1);
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Hop(-1, 0);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Hop(1, 0);
    }

    private void Handle(List<PondEvent> events)
    {
        foreach (var e in events)
        {
            _view.OnEvent(e);
            if (e.Type == PondEventType.Hopped) ArcadeFeedback.Play(UiCue.Press);
            else if (e.Type == PondEventType.Reached)
            {
                Crossings++;
                Phase = PondPhase.Crossed;
                _timer = 0f;
                ArcadeFeedback.Play(UiCue.LevelUp);
                // Record progress at once, in case the app is closed before the next frame.
                TrackScore();
            }
            else
            {
                Lives--;
                Phase = PondPhase.Down;
                _timer = 0f;
                ArcadeFeedback.Play(UiCue.Lock);
            }
        }
        events.Clear();
    }

    private void Next()
    {
        if (Phase == PondPhase.Crossed)
        {
            Level++;
            if (Crossings % LifeEvery == 0 && Lives < MaxLives) Lives++;
            LoadLevel();
        }
        else if (Lives <= 0)
        {
            _over = true;
            ArcadeFeedback.Play(UiCue.GameOver);
            TrackScore();
        }
        else
        {
            World.Respawn();
            Phase = PondPhase.Playing;
            _view.OnRespawn();
        }
    }
}
