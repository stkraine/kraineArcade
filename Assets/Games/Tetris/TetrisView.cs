using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws the Tetris playfield, hold and next boxes, score and touch controls with uGUI.
/// </summary>
public class TetrisView : MonoBehaviour
{
    private const float Cell = 66f;
    private const float PreviewCell = 36f;

    private static readonly Color EmptyCell = new Color32(22, 27, 43, 255);

    public HoldButton LeftButton { get; private set; }
    public HoldButton RightButton { get; private set; }
    public HoldButton SoftDropButton { get; private set; }

    private TetrisGameController _controller;
    private Image[,] _cells;
    private Image[] _hold;
    private Image[][] _next;
    private Text _score, _best, _level, _lines, _overlayTitle, _overlayDetail, _resumeLabel;
    private GameObject _overlay;

    public static Color PieceColor(TetrominoType type)
    {
        switch (type)
        {
            case TetrominoType.I: return new Color32(64, 207, 240, 255);
            case TetrominoType.O: return new Color32(247, 208, 62, 255);
            case TetrominoType.T: return new Color32(186, 87, 214, 255);
            case TetrominoType.S: return new Color32(86, 201, 92, 255);
            case TetrominoType.Z: return new Color32(235, 76, 82, 255);
            case TetrominoType.J: return new Color32(61, 103, 224, 255);
            default: return new Color32(242, 146, 48, 255);
        }
    }

    public void Build(TetrisGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("TetrisCanvas");
        BuildHeader(root);
        BuildBoard(root);
        BuildSidePanels(root);
        BuildControls(root);
        BuildOverlay(root);
    }

    private void BuildHeader(Transform root)
    {
        AddButton(root, "MENU", 30, 30, 200, 100, _controller.QuitToMenu);
        AddButton(root, "PAUSE", 850, 30, 200, 100, () => _controller.SetPaused(true));
        UiFactory.Place(UiFactory.CreateText(root, "TETRIS", 68, Color.white).rectTransform, 240, 30, 600, 100);
    }

    private void BuildBoard(Transform root)
    {
        var frame = UiFactory.CreateImage(root, "Board", UiFactory.Panel).rectTransform;
        UiFactory.Place(frame, 204, 164, Cell * 10 + 12, Cell * 20 + 12);

        _cells = new Image[TetrisGuideline.VisibleWidth, TetrisGuideline.VisibleHeight];
        for (int x = 0; x < TetrisGuideline.VisibleWidth; x++)
        {
            for (int y = 0; y < TetrisGuideline.VisibleHeight; y++)
            {
                _cells[x, y] = UiFactory.CreateImage(frame, "Cell", EmptyCell);
                UiFactory.Place(_cells[x, y].rectTransform,
                    7 + x * Cell, 7 + (TetrisGuideline.VisibleHeight - 1 - y) * Cell, Cell - 2, Cell - 2);
            }
        }
    }

    private void BuildSidePanels(Transform root)
    {
        var hold = AddPanel(root, "HOLD", 18, 164, 174, 190);
        _hold = AddPreview(hold, 15, 70);

        _score = AddStat(root, "SCORE", 390);
        _level = AddStat(root, "LEVEL", 560);
        _lines = AddStat(root, "LINES", 730);
        _best = AddStat(root, "BEST", 900);

        var next = AddPanel(root, "NEXT", 888, 164, 174, 700);
        _next = new Image[5][];
        for (int i = 0; i < _next.Length; i++)
            _next[i] = AddPreview(next, 15, 80 + i * 120);
    }

    private void BuildControls(Transform root)
    {
        AddButton(root, "HOLD", 30, 1520, 240, 160, _controller.Hold);
        AddButton(root, "ROTATE L", 290, 1520, 240, 160, _controller.RotateCounterClockwise, true);
        AddButton(root, "ROTATE R", 550, 1520, 240, 160, _controller.RotateClockwise, true);
        AddButton(root, "DROP", 810, 1520, 240, 160, _controller.HardDrop, true);

        LeftButton = AddHoldButton(root, "←", 30, 1710, 330);
        LeftButton.Pressed += _controller.MoveLeft;
        SoftDropButton = AddHoldButton(root, "↓", 375, 1710, 330);
        RightButton = AddHoldButton(root, "→", 720, 1710, 330);
        RightButton.Pressed += _controller.MoveRight;
    }

    private void BuildOverlay(Transform root)
    {
        var shade = UiFactory.CreateImage(root, "Overlay", new Color(0.03f, 0.04f, 0.08f, 0.9f));
        shade.raycastTarget = true; // blocks the controls underneath
        UiFactory.Place(shade.rectTransform, 0, 0, UiFactory.Width, UiFactory.Height);
        _overlay = shade.gameObject;

        _overlayTitle = UiFactory.CreateText(shade.transform, "", 100, Color.white);
        UiFactory.Place(_overlayTitle.rectTransform, 0, 560, UiFactory.Width, 130);
        _overlayDetail = UiFactory.CreateText(shade.transform, "", 46, UiFactory.Muted, FontStyle.Normal);
        UiFactory.Place(_overlayDetail.rectTransform, 0, 710, UiFactory.Width, 70);

        var primary = AddButton(shade.transform, "RESUME", 290, 860, 500, 130, () =>
        {
            if (_controller.Game.IsGameOver) _controller.Restart();
            else _controller.SetPaused(false);
        });
        _resumeLabel = primary.GetComponentInChildren<Text>();
        AddButton(shade.transform, "MAIN MENU", 290, 1020, 500, 130, _controller.QuitToMenu);
        _overlay.SetActive(false);
    }

    public void Render()
    {
        var game = _controller.Game;
        for (int x = 0; x < TetrisGuideline.VisibleWidth; x++)
        {
            for (int y = 0; y < TetrisGuideline.VisibleHeight; y++)
            {
                var locked = game.Board.GetCell(x, y);
                _cells[x, y].color = locked.HasValue ? PieceColor(locked.Value) : EmptyCell;
            }
        }

        var piece = game.ActivePiece;
        if (piece != null && !game.IsGameOver)
        {
            var ghostOrigin = new GridPosition(piece.Position.X, game.Board.GetGhostY(piece));
            Paint(Tetromino.GetCells(piece.Type, piece.Rotation, ghostOrigin),
                Color.Lerp(EmptyCell, PieceColor(piece.Type), 0.3f));
            Paint(piece.GetCells(), PieceColor(piece.Type));
        }

        var holdColorScale = game.HoldUsed ? 0.45f : 0f;
        ShowPreview(_hold, game.HoldPiece, holdColorScale);
        int index = 0;
        foreach (var type in game.GetPreview())
        {
            if (index >= _next.Length) break;
            ShowPreview(_next[index++], type, 0f);
        }

        _score.text = game.Score.ToString();
        _level.text = game.Level.ToString();
        _lines.text = game.LinesClearedTotal.ToString();
        _best.text = _controller.BestScore.ToString();

        _overlay.SetActive(_controller.IsPaused || game.IsGameOver);
        _overlayTitle.text = game.IsGameOver ? "GAME OVER" : "PAUSED";
        _overlayDetail.text = "Score  " + game.Score;
        _resumeLabel.text = game.IsGameOver ? "PLAY AGAIN" : "RESUME";
    }

    private void Paint(GridPosition[] cells, Color color)
    {
        foreach (var c in cells)
        {
            if (c.X >= 0 && c.X < TetrisGuideline.VisibleWidth && c.Y >= 0 && c.Y < TetrisGuideline.VisibleHeight)
                _cells[c.X, c.Y].color = color;
        }
    }

    private static void ShowPreview(Image[] blocks, TetrominoType? type, float dim)
    {
        for (int i = 0; i < blocks.Length; i++)
            blocks[i].enabled = type.HasValue;
        if (!type.HasValue) return;

        var local = Tetromino.GetLocalCells(type.Value, RotationState.North);
        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (var c in local)
        {
            minX = Math.Min(minX, c.X);
            maxX = Math.Max(maxX, c.X);
            minY = Math.Min(minY, c.Y);
            maxY = Math.Max(maxY, c.Y);
        }

        // Center the shape within the 4x2 preview area.
        float offsetX = (4 - (maxX - minX + 1)) * PreviewCell / 2f;
        float offsetY = (2 - (maxY - minY + 1)) * PreviewCell / 2f;
        for (int i = 0; i < blocks.Length; i++)
        {
            blocks[i].color = Color.Lerp(PieceColor(type.Value), UiFactory.Panel, dim);
            blocks[i].rectTransform.anchoredPosition = new Vector2(
                offsetX + (local[i].X - minX) * PreviewCell,
                -(offsetY + (maxY - local[i].Y) * PreviewCell));
        }
    }

    private static Image[] AddPreview(Transform parent, float x, float y)
    {
        var area = UiFactory.CreateRect(parent, "Preview");
        UiFactory.Place(area, x, y, PreviewCell * 4, PreviewCell * 2);
        var blocks = new Image[4];
        for (int i = 0; i < blocks.Length; i++)
        {
            blocks[i] = UiFactory.CreateImage(area, "Block", Color.white);
            UiFactory.Place(blocks[i].rectTransform, 0, 0, PreviewCell - 3, PreviewCell - 3);
            blocks[i].enabled = false;
        }
        return blocks;
    }

    private static RectTransform AddPanel(Transform root, string title, float x, float y, float width, float height)
    {
        var panel = UiFactory.CreateImage(root, title + "Panel", UiFactory.Panel).rectTransform;
        UiFactory.Place(panel, x, y, width, height);
        UiFactory.Place(UiFactory.CreateText(panel, title, 32, UiFactory.Muted).rectTransform, 0, 8, width, 50);
        return panel;
    }

    private static Text AddStat(Transform root, string title, float y)
    {
        var panel = AddPanel(root, title, 18, y, 174, 140);
        var value = UiFactory.CreateText(panel, "0", 42, Color.white);
        UiFactory.Place(value.rectTransform, 0, 65, 174, 60);
        return value;
    }

    /// <param name="onPointerDown">Act on touch down instead of release, for time-critical controls.</param>
    private static GameObject AddButton(Transform parent, string label, float x, float y, float width,
                                        float height, Action action, bool onPointerDown = false)
    {
        var button = UiFactory.CreateButton(parent, label, label, UiFactory.Accent, 40);
        UiFactory.Place((RectTransform)button.transform, x, y, width, height);
        if (onPointerDown) button.gameObject.AddComponent<HoldButton>().Pressed += action;
        else button.onClick.AddListener(() => action());
        return button.gameObject;
    }

    private static HoldButton AddHoldButton(Transform parent, string label, float x, float y, float width)
    {
        var button = UiFactory.CreateButton(parent, label, label, UiFactory.Accent, 90);
        UiFactory.Place((RectTransform)button.transform, x, y, width, 180);
        return button.gameObject.AddComponent<HoldButton>();
    }
}
