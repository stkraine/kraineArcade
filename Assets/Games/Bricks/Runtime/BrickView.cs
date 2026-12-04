using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the bricks, ball and paddle, and the finger pad underneath.</summary>
public class BrickView : MonoBehaviour
{
    private const float Unit = 10f; // design units per field unit
    private const float GameOverInputDelay = 0.8f;
    private const float CheerTime = 1.2f;

    private BrickGameController _controller;
    private RectTransform _field, _ball, _paddle;
    private readonly Image[,] _bricks = new Image[BrickGame.Columns, BrickGame.Rows];
    private Text _score, _lives, _best, _cheer;
    private GameObject _hint;
    private ArcadeModal _modal;
    private float _cheerAge = 10f;
    private bool _showingOver;

    public void Build(BrickGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("BricksCanvas");
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        var field = UiFactory.CreateBand(root, "Field", 0.5f, BrickGame.Height * Unit);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 320);

        BuildHeader(header);
        BuildField(field);

        var pad = BrickArt.Box(controls, "Pad", ArcadeTheme.Panel, 40, 40, 1000, 240, ArcadeTheme.CardRadius);
        UiFactory.Stretch(UiFactory.CreateText(pad.transform, "< slide your finger here >", ArcadeTheme.BodySize,
            ArcadeTheme.TextMuted, false).rectTransform);
        AddDrag(pad);

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.Game.IsOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        // Changing the paddle starts a fresh run.
        _modal.AddChoice("PADDLE", () => "PADDLE: " + (_controller.Narrow ? "SMALL" : "WIDE"), () =>
        {
            _controller.Narrow = !_controller.Narrow;
            _controller.Restart();
            _controller.SetPaused(true);
        });
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
    }

    private void BuildHeader(Transform header)
    {
        UiFactory.Place(UiFactory.CreateText(header, "Brick Breaker", 72, ArcadeTheme.Text).rectTransform, 30, 20, 700, 140);
        var pause = UiFactory.CreateButton(header, "PauseButton", "PAUSE", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)pause.transform, 810, 20, 240, 140);
        pause.onClick.AddListener(() => _controller.SetPaused(true));
        _score = UiFactory.CreateStatTile(header, "BRICKS", 40, 180, 320, 150, 60);
        _lives = UiFactory.CreateStatTile(header, "BALLS", 380, 180, 320, 150, 60);
        _best = UiFactory.CreateStatTile(header, "BEST", 720, 180, 320, 150, 60);
    }

    private void BuildField(Transform band)
    {
        var frame = BrickArt.Box(band, "Sky", BrickArt.Field, (UiFactory.Width - BrickGame.Width * Unit) / 2f, 0,
            BrickGame.Width * Unit, BrickGame.Height * Unit, 40f);
        _field = frame.rectTransform;
        AddDrag(frame);

        for (int c = 0; c < BrickGame.Columns; c++)
            for (int r = 0; r < BrickGame.Rows; r++)
            {
                var rect = BrickGame.BrickRect(c, r);
                _bricks[c, r] = BrickArt.Box(_field, "Brick", BrickArt.RowColor(r), rect.xMin * Unit + 4,
                    (BrickGame.Height - rect.yMax) * Unit + 4, rect.width * Unit - 8, rect.height * Unit - 8, 16f);
            }

        float diameter = BrickGame.BallRadius * 2 * Unit;
        _paddle = BrickArt.Box(_field, "Paddle", BrickArt.Paddle, 0, 0, 100, BrickGame.PaddleHeight * Unit,
            BrickGame.PaddleHeight * Unit / 2f).rectTransform;
        _ball = BrickArt.Box(_field, "Ball", BrickArt.Ball, 0, 0, diameter, diameter, diameter / 2f).rectTransform;

        var hint = BrickArt.Box(_field, "Hint", ArcadeTheme.Well, 70, 800, 860, 100, ArcadeTheme.Radius);
        UiFactory.Stretch(UiFactory.CreateText(hint.transform, "Slide to aim, lift to launch!", 44, ArcadeTheme.Text)
            .rectTransform);
        _hint = hint.gameObject;
        _cheer = UiFactory.CreateText(_field, "", 80, ArcadeTheme.Text);
        UiFactory.Place(_cheer.rectTransform, 0, 640, BrickGame.Width * Unit, 120);
    }

    private void AddDrag(Image surface)
    {
        surface.raycastTarget = true;
        var drag = surface.gameObject.AddComponent<PaddleDrag>();
        drag.Field = _field;
        drag.Moved = _controller.MovePaddle;
        drag.Released = _controller.Launch;
    }

    // Field coordinates (y up) to a centre point measured from the field's bottom-left.
    private static void PlaceAt(RectTransform rect, float x, float y)
    {
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y) * Unit;
    }

    public void OnRestart()
    {
        _modal.Hide();
        _cheerAge = 10f;
    }

    public void OnEvent(BrickEvent happened)
    {
        if (happened == BrickEvent.Brick) ArcadeFeedback.Play(UiCue.LineClear);
        else if (happened == BrickEvent.Paddle || happened == BrickEvent.Wall) ArcadeFeedback.Play(UiCue.Lock);
        else if (happened == BrickEvent.LevelCleared)
        {
            ArcadeFeedback.Play(UiCue.LevelUp);
            Cheer("Level " + _controller.Game.Level + "!");
        }
        else if (happened == BrickEvent.LostBall) Cheer("Try again!");
        else if (happened == BrickEvent.GameOver) ArcadeFeedback.Play(UiCue.GameOver);
    }

    private void Cheer(string words)
    {
        _cheer.text = words;
        _cheerAge = 0f;
    }

    public void Render()
    {
        var game = _controller.Game;
        for (int c = 0; c < BrickGame.Columns; c++)
            for (int r = 0; r < BrickGame.Rows; r++)
                _bricks[c, r].enabled = game.Bricks[c, r];

        _paddle.sizeDelta = new Vector2(game.PaddleWidth * Unit, BrickGame.PaddleHeight * Unit);
        PlaceAt(_paddle, game.PaddleX, BrickGame.PaddleY);
        PlaceAt(_ball, game.Ball.x, game.Ball.y);

        _cheerAge += Time.deltaTime;
        _cheer.enabled = _cheerAge < CheerTime;
        bool still = ArcadeFeedback.ReduceMotion;
        _cheer.transform.localScale = Vector3.one *
            (still ? 1f : 1f + Mathf.Sin(Mathf.Clamp01(_cheerAge / 0.3f) * Mathf.PI) * 0.15f);
        _hint.SetActive(game.IsHeld && !game.IsOver);

        _score.text = game.Score.ToString();
        _lives.text = game.Lives.ToString();
        _best.text = _controller.BestScore.ToString();

        RenderModal(game);
    }

    private void RenderModal(BrickGame game)
    {
        if (!game.IsOver && !_controller.IsPaused)
        {
            if (_modal.IsOpen) _modal.Hide();
            return;
        }
        if (_modal.IsOpen && _showingOver == game.IsOver) return;

        _showingOver = game.IsOver;
        string score = game.Score.ToString();
        if (game.IsOver)
            _modal.Show("GREAT JOB!", score, "bricks broken", "PLAY AGAIN", _controller.IsNewBest, GameOverInputDelay);
        else
            _modal.Show("PAUSED", score, "Best  " + _controller.BestScore, "KEEP GOING", false, 0f);
    }
}
