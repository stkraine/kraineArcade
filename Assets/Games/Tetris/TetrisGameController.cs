using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Unity integration layer for Tetris: reads keyboard and touch input, applies gravity,
/// and keeps pause and best-score state. <see cref="TetrisView"/> draws the result.
/// </summary>
[RequireComponent(typeof(TetrisView))]
public class TetrisGameController : MonoBehaviour
{
    public const string BestScoreKey = "Tetris.BestScore";
    private const float SoftDropInterval = 0.05f;

    [Header("Config")]
    public int startLevel = 1;
    public int randomSeed = 0;
    public bool useRandomSeed = true;

    public TetrisGame Game { get; private set; }
    public bool IsPaused { get; private set; }
    public int BestScore { get; private set; }

    private readonly KeyRepeater _shift = new KeyRepeater(0.167f, 0.033f);
    private TetrisView _view;
    private float _fallTimer;
    private float _softDropTimer;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
        _view = GetComponent<TetrisView>();
        _view.Build(this);
        Restart();
    }

    public void Restart()
    {
        Game = new TetrisGame(useRandomSeed ? (int?)null : randomSeed, startLevel);
        IsPaused = false;
        _fallTimer = 0f;
        _softDropTimer = 0f;
    }

    private bool CanAct => Game != null && !IsPaused && !Game.IsGameOver;

    public void MoveLeft() { if (CanAct) Game.Move(-1, 0); }
    public void MoveRight() { if (CanAct) Game.Move(1, 0); }
    public void RotateClockwise() { if (CanAct) Game.Rotate(true); }
    public void RotateCounterClockwise() { if (CanAct) Game.Rotate(false); }
    public void Hold() { if (CanAct) Game.Hold(); }

    public void HardDrop()
    {
        if (!CanAct) return;
        Game.HardDrop();
        _fallTimer = 0f;
    }

    public void SetPaused(bool paused) => IsPaused = paused && !Game.IsGameOver;

    public void QuitToMenu()
    {
        SaveBestScore();
        SceneManager.LoadScene(SceneNames.Home);
    }

    private void Update()
    {
        // Escape is the Android back button.
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (Game.IsGameOver) QuitToMenu();
            else SetPaused(!IsPaused);
        }

        if (CanAct)
        {
            HandleInput(Time.deltaTime);
            HandleGravity(Time.deltaTime);
            Game.Tick(Time.deltaTime);
        }

        if (Game.Score > BestScore) BestScore = Game.Score;
        if (Game.IsGameOver) SaveBestScore();
        _view.Render();
    }

    private void HandleInput(float deltaSeconds)
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) MoveLeft();
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) MoveRight();
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.X)) RotateClockwise();
        if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.LeftControl)) RotateCounterClockwise();
        if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.LeftShift)) Hold();
        if (Input.GetKeyDown(KeyCode.Space)) HardDrop();

        int direction = 0;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) || _view.LeftButton.IsHeld) direction = -1;
        else if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) || _view.RightButton.IsHeld) direction = 1;
        for (int steps = _shift.Update(direction, deltaSeconds); steps > 0; steps--)
            Game.Move(direction, 0);

        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S) || _view.SoftDropButton.IsHeld)
        {
            _softDropTimer -= deltaSeconds;
            if (_softDropTimer <= 0f)
            {
                Game.SoftDrop();
                _softDropTimer = SoftDropInterval;
            }
        }
        else
        {
            _softDropTimer = 0f;
        }
    }

    private void HandleGravity(float deltaSeconds)
    {
        float interval = Game.GetFallIntervalMs() / 1000f;
        _fallTimer += deltaSeconds;
        while (_fallTimer >= interval)
        {
            _fallTimer -= interval;
            if (!Game.Move(0, -1))
            {
                _fallTimer = 0f;
                break;
            }
        }
    }

    private void SaveBestScore()
    {
        if (BestScore <= PlayerPrefs.GetInt(BestScoreKey, 0)) return;
        PlayerPrefs.SetInt(BestScoreKey, BestScore);
        PlayerPrefs.Save();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && Game != null) SetPaused(true);
    }
}
