using System.Collections.Generic;
using UnityEngine;

public enum MarblePhase { Rolling, Fell, Reached }

/// <summary>
/// Runs Marble Maze: tilt input, levels, lives, and the score, which is the number of levels cleared.
/// <see cref="MarbleView"/> draws it.
/// </summary>
[RequireComponent(typeof(MarbleView))]
public class MarbleGameController : GameShell
{
    private const string TiltKey = "MarbleMaze.Tilt";
    private const int StartLives = 3, MaxLives = 5, LifeEvery = 4;
    private const float FellSeconds = 1.0f, ReachedSeconds = 1.0f;
    // A tilt of about 25 degrees from the held position is full tilt.
    private const float FullTilt = 0.42f;

    public MarbleWorld World { get; private set; }
    public MarblePhase Phase { get; private set; }
    public int Level { get; private set; }
    public int Lives { get; private set; }
    public int Cleared { get; private set; }

    public override string GameId => MarbleEntry.Id;
    public override int CurrentScore => Cleared;
    public override bool IsOver => _over;

    /// <summary>Whether the phone's tilt steers. Without a motion sensor the touch pad is used.</summary>
    public static bool HasSensor => SystemInfo.supportsGyroscope || SystemInfo.supportsAccelerometer;

    public bool UseTilt
    {
        get => HasSensor && PlayerPrefs.GetInt(TiltKey, 1) == 1;
        set => PlayerPrefs.SetInt(TiltKey, value ? 1 : 0);
    }

    private MarbleView _view;
    private float _timer;
    private bool _over;
    private Vector2 _baseline;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        if (SystemInfo.supportsGyroscope) Input.gyro.enabled = true;
        _view = GetComponent<MarbleView>();
        _view.Build(this);
        Restart();
    }

    public void Restart()
    {
        Level = 1;
        Lives = StartLives;
        Cleared = 0;
        _over = false;
        BeginRun();
        LoadLevel();
        _view.OnRestart();
    }

    private void LoadLevel()
    {
        World = new MarbleWorld(Level);
        Phase = MarblePhase.Rolling;
        _timer = 0f;
        Recenter();
        _view.OnLevel();
    }

    /// <summary>Treats the way the phone is held right now as flat.</summary>
    public void Recenter() => _baseline = Lean();

    // How far the phone leans: x to the right, and y toward the top of the screen being raised.
    private static Vector2 Lean()
    {
        if (!HasSensor) return Vector2.zero;
        var gravity = SystemInfo.supportsGyroscope ? Input.gyro.gravity : Input.acceleration;
        return new Vector2(gravity.x, gravity.y);
    }

    private Vector2 ReadTilt()
    {
        var keys = new Vector2(
            (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f),
            (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f));
        if (keys != Vector2.zero) return keys;
        if (!UseTilt) return _view.PadValue;
        var lean = (Lean() - _baseline) / FullTilt;
        // Raising the top edge makes gravity's y part less negative: that rolls the marble toward the top.
        return new Vector2(lean.x, -lean.y);
    }

    private void Update()
    {
        UpdateShell();

        if (!IsPaused && !_over)
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);
            if (Phase == MarblePhase.Rolling)
            {
                World.SetTilt(ReadTilt());
                World.Step(dt);
                Handle(World.Events);
            }
            else
            {
                _timer += dt;
                if (_timer >= (Phase == MarblePhase.Fell ? FellSeconds : ReachedSeconds)) Next();
            }
        }

        TrackScore();
        _view.Render();
    }

    private void Handle(List<MarbleEvent> events)
    {
        foreach (var e in events)
        {
            _view.OnEvent(e);
            if (e.Type == MarbleEventType.Reached)
            {
                Cleared++;
                Phase = MarblePhase.Reached;
                _timer = 0f;
                ArcadeFeedback.Play(UiCue.LevelUp);
                // Record progress at once, in case the app is closed before the next frame.
                TrackScore();
            }
            else
            {
                Lives--;
                Phase = MarblePhase.Fell;
                _timer = 0f;
                ArcadeFeedback.Play(UiCue.Lock);
            }
        }
        events.Clear();
    }

    private void Next()
    {
        if (Phase == MarblePhase.Reached)
        {
            Level++;
            if (Cleared % LifeEvery == 0 && Lives < MaxLives) Lives++;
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
            Phase = MarblePhase.Rolling;
            _view.OnRespawn();
        }
    }
}
