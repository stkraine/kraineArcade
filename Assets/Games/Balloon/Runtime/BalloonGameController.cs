using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs Balloon Float: steering by tilting the phone (or a touch strip or the keyboard), the lives, and the
/// score, which is metres climbed plus ten for every star. <see cref="BalloonView"/> draws it.
/// </summary>
[RequireComponent(typeof(BalloonView))]
public class BalloonGameController : GameShell
{
    private const string TiltKey = "BalloonFloat.Tilt";
    // A tilt of about 25 degrees from the held position is full steering.
    private const float FullTilt = 0.42f;

    public BalloonWorld World { get; private set; }

    public override string GameId => BalloonEntry.Id;
    public override int CurrentScore => World != null ? World.Score : 0;
    public override bool IsOver => World != null && World.IsOver;

    /// <summary>Whether the phone's tilt steers. Without a motion sensor the touch strip is used.</summary>
    public static bool HasSensor => SystemInfo.supportsGyroscope || SystemInfo.supportsAccelerometer;

    public bool UseTilt
    {
        get => HasSensor && PlayerPrefs.GetInt(TiltKey, 1) == 1;
        set => PlayerPrefs.SetInt(TiltKey, value ? 1 : 0);
    }

    private readonly System.Random _random = new System.Random();
    private BalloonView _view;
    private float _baseline;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        if (SystemInfo.supportsGyroscope) Input.gyro.enabled = true;
        _view = GetComponent<BalloonView>();
        _view.Build(this);
        Restart();
    }

    public void Restart()
    {
        World = new BalloonWorld(_random);
        BeginRun();
        Recenter();
        _view.OnRestart();
    }

    /// <summary>Treats the way the phone is held right now as "straight up".</summary>
    public void Recenter() => _baseline = Sideways();

    // How far the phone leans to the right: the sideways part of gravity.
    private static float Sideways()
    {
        if (!HasSensor) return 0f;
        return SystemInfo.supportsGyroscope ? Input.gyro.gravity.x : Input.acceleration.x;
    }

    private float ReadSteer()
    {
        float keys = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                     - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        if (keys != 0f) return keys;
        if (UseTilt) return Mathf.Clamp((Sideways() - _baseline) / FullTilt, -1f, 1f);
        return _view.StripValue;
    }

    private void Update()
    {
        UpdateShell();

        if (!IsPaused && !IsOver)
        {
            World.SetTilt(ReadSteer());
            World.Step(Mathf.Min(Time.deltaTime, 1f / 20f));
            Handle(World.Events);
        }

        TrackScore();
        _view.Render();
    }

    private void Handle(List<BalloonEvent> events)
    {
        foreach (var e in events)
        {
            _view.OnEvent(e);
            if (e.Type == BalloonEventType.StarCollected) ArcadeFeedback.Play(UiCue.LineClear);
            else if (e.Type == BalloonEventType.Hit) ArcadeFeedback.Play(UiCue.Lock);
            else
            {
                ArcadeFeedback.Play(UiCue.GameOver);
                // Record the result at once, in case the app is closed before the next frame.
                TrackScore();
            }
        }
        events.Clear();
    }
}
