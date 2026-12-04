using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the garden, snake, snacks and the large child-friendly controls.</summary>
public class SnakeView : MonoBehaviour
{
    private const float Cell = 82f;
    private const float Inset = 12f;
    private const float GameOverInputDelay = 0.8f;

    private static readonly Color GrassLight = new Color32(250, 250, 232, 255);
    private static readonly Color GrassDark = new Color32(242, 245, 220, 255);

    private static readonly string[] Cheers = { "Yum!", "Tasty!", "Munch!", "Yay!" };

    private SnakeGameController _controller;
    private RectTransform _garden, _pieces, _head, _snack;
    private readonly List<Image> _body = new List<Image>();
    private Text _eaten, _best, _cheer;
    private GameObject _hint;
    private ArcadeModal _modal;
    private int _snackKind = -1;
    private float _cheerAge = 10f;
    private bool _showingOver;

    public void Build(SnakeGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("SnakeCanvas");
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        var field = UiFactory.CreateBand(root, "Field", 0.5f, SnakeGame.Height * Cell + Inset * 2);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 320);

        BuildHeader(header);
        BuildGarden(field);
        BuildControls(controls);

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.Game.IsOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        // Changing the walls starts a fresh run.
        _modal.AddToggle("WALLS", () => !_controller.Gentle, walls =>
        {
            _controller.Gentle = !walls;
            _controller.Restart();
        });
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
    }

    private void BuildHeader(Transform header)
    {
        UiFactory.Place(UiFactory.CreateText(header, "Snack Snake", 72, ArcadeTheme.Text).rectTransform, 30, 20, 700, 140);
        var pause = UiFactory.CreateButton(header, "PauseButton", "PAUSE", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)pause.transform, 810, 20, 240, 140);
        pause.onClick.AddListener(() => _controller.SetPaused(true));
        _eaten = UiFactory.CreateStatTile(header, "SNACKS", 180, 180, 340, 150, 60);
        _best = UiFactory.CreateStatTile(header, "BEST", 560, 180, 340, 150, 60);
    }

    private void BuildGarden(Transform field)
    {
        float width = SnakeGame.Width * Cell + Inset * 2;
        float height = SnakeGame.Height * Cell + Inset * 2;
        var frame = UiFactory.CreateImage(field, "Garden", new Color32(206, 232, 192, 255), 40f);
        frame.raycastTarget = true;
        _garden = frame.rectTransform;
        UiFactory.Place(_garden, (UiFactory.Width - width) / 2f, 0, width, height);
        frame.gameObject.AddComponent<SwipeArea>().Swiped += _controller.Steer;

        for (int x = 0; x < SnakeGame.Width; x++)
            for (int y = 0; y < SnakeGame.Height; y++)
            {
                var tile = UiFactory.CreateImage(_garden, "Tile", (x + y) % 2 == 0 ? GrassLight : GrassDark, 20f);
                UiFactory.Place(tile.rectTransform, Inset + x * Cell, Inset + y * Cell, Cell, Cell);
            }

        _pieces = UiFactory.CreateRect(_garden, "Pieces");
        UiFactory.Stretch(_pieces);
        _head = SnakeArt.Head(_pieces, Cell * 0.9f);

        // Near the bottom, on its own backing so a snack never makes it hard to read.
        var hint = UiFactory.CreateImage(_garden, "Hint", ArcadeTheme.Well);
        UiFactory.Place(hint.rectTransform, (width - 860) / 2f, height * 0.72f, 860, 100);
        UiFactory.Stretch(UiFactory.CreateText(hint.transform, "Swipe or tap an arrow to start!", 44, ArcadeTheme.Text)
            .rectTransform);
        _hint = hint.gameObject;
        _cheer = UiFactory.CreateText(_garden, "", 80, ArcadeTheme.Text);
        UiFactory.Place(_cheer.rectTransform, 0, height * 0.16f, width, 100);
    }

    // Left and right sit at the sides; up and down are stacked in the middle. All are large.
    private void BuildControls(Transform controls)
    {
        AddArrow(controls, "LeftButton", Vector2Int.left, UiSprites.ArrowLeft(), 40, 75, 300, 170);
        AddArrow(controls, "UpButton", Vector2Int.up, UiSprites.ArrowUp(), 390, 0, 300, 150);
        AddArrow(controls, "DownButton", Vector2Int.down, UiSprites.ArrowDown(), 390, 165, 300, 150);
        AddArrow(controls, "RightButton", Vector2Int.right, UiSprites.ArrowRight(), 740, 75, 300, 170);
    }

    private void AddArrow(Transform parent, string name, Vector2Int direction, Sprite icon,
                          float x, float y, float width, float height)
    {
        var button = UiFactory.CreateButton(parent, name, "", ButtonRole.Control);
        UiFactory.Place((RectTransform)button.transform, x, y, width, height);
        UiFactory.CreateIcon(button.transform, icon, 120f);
        // Steer on touch-down; waiting for release would feel late.
        button.gameObject.AddComponent<TouchDown>().Pressed = () => _controller.Steer(direction);
    }

    private Vector2 CellCenter(Vector2Int cell) => new Vector2(
        (cell.x - (SnakeGame.Width - 1) / 2f) * Cell,
        (cell.y - (SnakeGame.Height - 1) / 2f) * Cell);

    public void OnRestart()
    {
        _modal.Hide();
        _snackKind = -1;
        _cheerAge = 10f;
    }

    public void OnAte()
    {
        ArcadeFeedback.Play(UiCue.LineClear);
        _cheer.text = Cheers[_controller.Game.Eaten % Cheers.Length];
        _cheerAge = 0f;
        _snackKind = -1;
    }

    public void Render()
    {
        var game = _controller.Game;
        var body = game.Body;

        // Each segment is a circle plus a link halfway toward the head, so the body reads as one
        // piece. It narrows toward the tail. Later parts are drawn underneath.
        int parts = (body.Count - 1) * 2;
        while (_body.Count < parts)
        {
            var part = SnakeArt.Circle(_pieces, Color.white, Cell);
            part.transform.SetAsFirstSibling();
            _body.Add(part);
        }
        for (int i = 0; i < _body.Count; i++)
        {
            bool used = i < parts;
            _body[i].gameObject.SetActive(used);
            if (!used) continue;

            int segment = i / 2 + 1;
            bool link = i % 2 == 0;
            Vector2 center = CellCenter(body[segment]);
            if (link)
            {
                // No link across the garden when the snake wraps through a wall.
                if ((body[segment] - body[segment - 1]).sqrMagnitude > 1)
                {
                    _body[i].gameObject.SetActive(false);
                    continue;
                }
                center = (center + CellCenter(body[segment - 1])) / 2f;
            }

            float size = Cell * Mathf.Lerp(0.94f, 0.66f, (float)(segment - 1) / Mathf.Max(1, body.Count - 2));
            _body[i].color = SnakeArt.BodyColor((segment - 1) / 2);
            _body[i].pixelsPerUnitMultiplier = UiSprites.CornerPixels / (size / 2f);
            _body[i].rectTransform.sizeDelta = new Vector2(size, size);
            SnakeArt.Center(_body[i].rectTransform, center.x, center.y);
        }

        SnakeArt.Center(_head, CellCenter(body[0]).x, CellCenter(body[0]).y);
        var d = game.Direction;
        _head.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
        _head.SetAsLastSibling();

        if (_snackKind != game.FoodKind || _snack == null)
        {
            if (_snack != null) Destroy(_snack.gameObject);
            _snackKind = game.FoodKind;
            _snack = SnakeArt.Snack(_pieces, _snackKind, Cell * 0.92f);
        }
        SnakeArt.Center(_snack, CellCenter(game.Food).x, CellCenter(game.Food).y);
        bool still = ArcadeFeedback.ReduceMotion;
        _snack.localScale = Vector3.one * (still ? 1f : 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.07f);

        _cheerAge += Time.deltaTime;
        _cheer.enabled = _cheerAge < 0.8f;
        _cheer.canvasRenderer.SetAlpha(1f - Mathf.Clamp01((_cheerAge - 0.4f) / 0.4f));
        _hint.SetActive(_controller.IsWaiting);
        _hint.transform.SetAsLastSibling();
        _eaten.text = game.Eaten.ToString();
        _best.text = _controller.BestScore.ToString();

        RenderModal(game);
    }

    private void RenderModal(SnakeGame game)
    {
        if (!game.IsOver && !_controller.IsPaused)
        {
            if (_modal.IsOpen) _modal.Hide();
            return;
        }
        if (_modal.IsOpen && _showingOver == game.IsOver) return;

        _showingOver = game.IsOver;
        string snacks = game.Eaten.ToString();
        string best = "Best  " + _controller.BestScore;
        if (game.IsOver)
        {
            _modal.Show(_controller.Won ? "YOU WIN!" : "GREAT JOB!", snacks, "snacks munched", "PLAY AGAIN",
                _controller.IsNewBest, GameOverInputDelay);
        }
        else
        {
            _modal.Show("PAUSED", snacks, best, "KEEP GOING", false, 0f);
        }
    }
}
