using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws the Tetris playfield, hold and next boxes, score and touch controls with uGUI.
/// </summary>
public class TetrisView : MonoBehaviour
{
    private const float Cell = 66f;
    private const string SymbolsKey = "Tetris.Symbols";
    private const float GameOverInputDelay = 0.4f;

    public RectTransform LeftKey { get; private set; }
    public RectTransform RightKey { get; private set; }
    public RectTransform SoftDropKey { get; private set; }
    public TouchPad Pad { get; private set; }

    private TetrisGameController _controller;
    private TetrisBlock[,] _cells;
    private TetrisBlock[] _hold;
    private TetrisBlock[][] _next;
    private float[] _nextSizes;
    private Text _score, _best, _level, _lines, _used;
    private ArcadeModal _modal;
    private TetrisEffects _effects;
    private float _levelPulse = 1f;
    private bool _showingGameOver;

    private static bool Symbols
    {
        get => PlayerPrefs.GetInt(SymbolsKey, 0) == 1;
        set => PlayerPrefs.SetInt(SymbolsKey, value ? 1 : 0);
    }

    public void Build(TetrisGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("TetrisCanvas");
        // Header pins to the top, controls to the bottom, and the playfield sits between them.
        var header = UiFactory.CreateBand(root, "Header", 0f, 170);
        var field = UiFactory.CreateBand(root, "Field", 0.3f, 1344);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 400);
        BuildHeader(header);
        BuildBoard(field);
        BuildSidePanels(field);
        BuildControls(controls);

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.Game.IsGameOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        _modal.AddToggle("SYMBOLS", () => Symbols, value => Symbols = value);
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
    }

    private void BuildHeader(Transform header)
    {
        UiFactory.Place(UiFactory.CreateText(header, "TETRIS", 76, ArcadeTheme.Text).rectTransform, 240, 20, 600, 140);
        var pause = UiFactory.CreateButton(header, "PauseButton", "PAUSE", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)pause.transform, 840, 20, 210, 140);
        pause.onClick.AddListener(() => _controller.SetPaused(true));
    }

    private void BuildBoard(Transform field)
    {
        var frame = UiFactory.CreateImage(field, "Board", ArcadeTheme.Panel).rectTransform;
        UiFactory.Place(frame, 204, 6, Cell * 10 + 12, Cell * 20 + 12);

        _cells = new TetrisBlock[TetrisGuideline.VisibleWidth, TetrisGuideline.VisibleHeight];
        for (int x = 0; x < TetrisGuideline.VisibleWidth; x++)
            for (int y = 0; y < TetrisGuideline.VisibleHeight; y++)
                _cells[x, y] = new TetrisBlock(frame,
                    7 + x * Cell, 7 + (TetrisGuideline.VisibleHeight - 1 - y) * Cell, Cell - 2, 12f);

        _effects = gameObject.AddComponent<TetrisEffects>();
        _effects.Init(frame, Cell);
    }

    private void BuildSidePanels(Transform field)
    {
        var hold = AddPanel(field, "HOLD", 14, 6, 182, 210);
        _hold = AddPreview(hold, 19, 78, 36f);
        _used = UiFactory.CreateText(hold, "USED", ArcadeTheme.LabelSize, ArcadeTheme.TextMuted);
        UiFactory.Place(_used.rectTransform, 0, 156, 182, 48);

        _score = UiFactory.CreateStatTile(field, "SCORE", 14, 240, 182, 190, 60);
        _level = UiFactory.CreateStatTile(field, "LEVEL", 14, 454, 182, 140);
        _lines = UiFactory.CreateStatTile(field, "LINES", 14, 618, 182, 140);
        _best = UiFactory.CreateStatTile(field, "BEST", 14, 782, 182, 140);

        // The next piece is large; the two after it are smaller.
        var next = AddPanel(field, "NEXT", 884, 6, 182, 480);
        _nextSizes = new[] { 40f, 32f, 32f };
        _next = new[]
        {
            AddPreview(next, 11, 90, 40f),
            AddPreview(next, 27, 230, 32f),
            AddPreview(next, 27, 350, 32f),
        };
    }

    private void BuildControls(Transform controls)
    {
        var surface = UiFactory.CreateImage(controls, "TouchPad", ArcadeTheme.Transparent, 0f);
        surface.raycastTarget = true;
        UiFactory.Stretch(surface.rectTransform);
        Pad = surface.gameObject.AddComponent<TouchPad>();

        // Left thumb: hold and movement. Right thumb: rotation, with drop well below it.
        AddKey(surface.transform, "HoldKey", ButtonRole.Secondary, 30, 8, 300, 160, _controller.Hold, "HOLD");
        AddKey(surface.transform, "RotateLeftKey", ButtonRole.Secondary, 540, 8, 240, 160,
            _controller.RotateCounterClockwise, icon: UiSprites.RotateCounterClockwise());
        AddKey(surface.transform, "RotateRightKey", ButtonRole.Secondary, 810, 8, 240, 160,
            _controller.RotateClockwise, icon: UiSprites.RotateClockwise());

        LeftKey = AddKey(surface.transform, "LeftKey", ButtonRole.Control, 30, 216, 210, 170,
            _controller.MoveLeft, icon: UiSprites.ArrowLeft());
        SoftDropKey = AddKey(surface.transform, "SoftDropKey", ButtonRole.Control, 246, 216, 210, 170,
            null, icon: UiSprites.ArrowDown());
        RightKey = AddKey(surface.transform, "RightKey", ButtonRole.Control, 462, 216, 210, 170,
            _controller.MoveRight, icon: UiSprites.ArrowRight());
        AddKey(surface.transform, "DropKey", ButtonRole.Primary, 720, 216, 330, 170, _controller.HardDrop, "DROP");
    }

    private RectTransform AddKey(Transform parent, string name, ButtonRole role, float x, float y, float width,
                                 float height, Action action, string label = "", Sprite icon = null)
    {
        var button = UiFactory.CreateButton(parent, name, label, role);
        var rect = (RectTransform)button.transform;
        UiFactory.Place(rect, x, y, width, height);
        // The pad handles touches for the whole group, so the key itself must not catch them.
        button.GetComponent<Image>().raycastTarget = false;
        if (icon != null) UiFactory.CreateIcon(rect, icon, 100f);
        Pad.Add(rect, action);
        return rect;
    }

    public void OnLocked(PieceLock info)
    {
        ArcadeFeedback.Play(UiCue.Lock);
        _effects.Flash(info.Cells);
        if (info.Rows.Count > 0)
        {
            ArcadeFeedback.Play(UiCue.LineClear);
            _effects.ClearRows(info.Rows);
            _effects.FloatText("+" + info.Points, info.Rows[info.Rows.Count - 1]);
        }
        if (info.LeveledUp)
        {
            ArcadeFeedback.Play(UiCue.LevelUp);
            _levelPulse = 0f;
        }
    }

    public void OnHardDrop(GridPosition[] landed, int distance, TetrominoType type)
    {
        ArcadeFeedback.Play(UiCue.HardDrop);
        _effects.Trail(landed, distance, TetrisPalette.PieceColor(type));
        _effects.Dip();
    }

    public void OnRestart()
    {
        _effects.Clear();
        _modal.Hide();
    }

    public void Render()
    {
        var game = _controller.Game;
        bool symbols = Symbols;
        for (int x = 0; x < TetrisGuideline.VisibleWidth; x++)
        {
            for (int y = 0; y < TetrisGuideline.VisibleHeight; y++)
            {
                var locked = game.Board.GetCell(x, y);
                if (locked.HasValue) _cells[x, y].ShowPiece(locked.Value, symbols);
                else _cells[x, y].ShowEmpty();
            }
        }

        var piece = game.ActivePiece;
        if (piece != null && !game.IsGameOver)
        {
            var ghostOrigin = new GridPosition(piece.Position.X, game.Board.GetGhostY(piece));
            foreach (var c in Tetromino.GetCells(piece.Type, piece.Rotation, ghostOrigin))
                if (IsVisible(c)) _cells[c.X, c.Y].ShowGhost(piece.Type);
            foreach (var c in piece.GetCells())
                if (IsVisible(c)) _cells[c.X, c.Y].ShowPiece(piece.Type, symbols);
        }

        ShowPreview(_hold, game.HoldPiece, 36f, game.HoldUsed ? 0.45f : 0f, symbols);
        _used.enabled = game.HoldUsed;
        int index = 0;
        foreach (var type in game.GetPreview())
        {
            if (index >= _next.Length) break;
            ShowPreview(_next[index], type, _nextSizes[index], 0f, symbols);
            index++;
        }

        _score.text = game.Score.ToString();
        _level.text = game.Level.ToString();
        _lines.text = game.LinesClearedTotal.ToString();
        _best.text = _controller.BestScore.ToString();

        _levelPulse = Mathf.Min(1f, _levelPulse + Time.deltaTime * 2f);
        float pulse = ArcadeFeedback.ReduceMotion ? 0f : Mathf.Sin(_levelPulse * Mathf.PI) * 0.25f;
        _level.transform.localScale = Vector3.one * (1f + pulse);

        RenderModal(game);
    }

    private void RenderModal(TetrisGame game)
    {
        bool over = game.IsGameOver;
        if (!over && !_controller.IsPaused)
        {
            if (_modal.IsOpen) _modal.Hide();
            return;
        }
        if (_modal.IsOpen && _showingGameOver == over) return;

        _showingGameOver = over;
        if (over)
        {
            ArcadeFeedback.Play(_controller.IsNewBest ? UiCue.NewBest : UiCue.GameOver);
            _modal.Show("GAME OVER", game.Score.ToString(), "Best  " + _controller.BestScore, "PLAY AGAIN",
                _controller.IsNewBest, GameOverInputDelay);
        }
        else
        {
            _modal.Show("PAUSED", game.Score.ToString(), "Best  " + _controller.BestScore, "RESUME", false, 0f);
        }
    }

    private static bool IsVisible(GridPosition c) =>
        c.X >= 0 && c.X < TetrisGuideline.VisibleWidth && c.Y >= 0 && c.Y < TetrisGuideline.VisibleHeight;

    private static void ShowPreview(TetrisBlock[] blocks, TetrominoType? type, float size, float dim, bool symbols)
    {
        foreach (var block in blocks)
            block.Visible = type.HasValue;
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
        float offsetX = (4 - (maxX - minX + 1)) * size / 2f;
        float offsetY = (2 - (maxY - minY + 1)) * size / 2f;
        for (int i = 0; i < blocks.Length; i++)
        {
            blocks[i].ShowPiece(type.Value, symbols, dim);
            blocks[i].Rect.anchoredPosition = new Vector2(
                offsetX + (local[i].X - minX) * size,
                -(offsetY + (maxY - local[i].Y) * size));
        }
    }

    private static TetrisBlock[] AddPreview(Transform parent, float x, float y, float size)
    {
        var area = UiFactory.CreateRect(parent, "Preview");
        UiFactory.Place(area, x, y, size * 4, size * 2);
        var blocks = new TetrisBlock[4];
        for (int i = 0; i < blocks.Length; i++)
        {
            blocks[i] = new TetrisBlock(area, 0, 0, size - 3, size * 0.2f);
            blocks[i].Visible = false;
        }
        return blocks;
    }

    private static RectTransform AddPanel(Transform parent, string title, float x, float y, float width, float height)
    {
        var panel = UiFactory.CreateImage(parent, title + "Panel", ArcadeTheme.Panel).rectTransform;
        UiFactory.Place(panel, x, y, width, height);
        UiFactory.Place(UiFactory.CreateText(panel, title, ArcadeTheme.LabelSize, ArcadeTheme.TextMuted, false)
            .rectTransform, 0, 8, width, 52);
        return panel;
    }
}
