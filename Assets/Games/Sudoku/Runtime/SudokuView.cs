using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the grid, number buttons and the pause and results screens.</summary>
public class SudokuView : MonoBehaviour
{
    private const float BoardWidth = 1020f;
    private const float CellGap = 5f;
    private const float BoxGap = 12f;
    private const float ResultsDelay = 0.7f;

    private static readonly Color BoxLine = new Color32(190, 170, 205, 255);
    private static readonly Color Conflict = new Color32(190, 60, 85, 255);

    private SudokuGameController _controller;
    private RectTransform _field, _grid, _pad;
    private Image[] _cells;
    private Text[] _numbers;
    private Text _level, _left, _solved;
    private ArcadeModal _modal;
    private bool _showingOver;
    private float _wonAge;

    public void Build(SudokuGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("SudokuCanvas");
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        _field = UiFactory.CreateBand(root, "Field", 0.5f, BoardWidth);
        _pad = UiFactory.CreateBand(root, "Controls", 1f, 360);

        UiFactory.Place(UiFactory.CreateText(header, "Sudoku", 72, ArcadeTheme.Text).rectTransform, 30, 20, 720, 130);
        var pause = UiFactory.CreateButton(header, "PauseButton", "PAUSE", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)pause.transform, 810, 20, 240, 130);
        pause.onClick.AddListener(() => _controller.SetPaused(true));
        _level = UiFactory.CreateStatTile(header, "LEVEL", 30, 170, 340, 150, 52);
        _left = UiFactory.CreateStatTile(header, "TO FILL", 390, 170, 320, 150, 60);
        _solved = UiFactory.CreateStatTile(header, "SOLVED", 730, 170, 320, 150, 60);

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.IsOver) _controller.Open();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        _modal.AddChoice("LevelChoice", () => "LEVEL: " + SudokuLevel.All[_controller.LevelIndex].Name, _controller.NextLevel);
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
    }

    public void OnOpen()
    {
        _modal.Hide();
        _wonAge = 0f;
        BuildGrid(_controller.Board.Level);
        BuildPad(_controller.Board.Size);
    }

    private static void Discard(RectTransform rect)
    {
        if (rect == null) return;
        // Inactive at once, so the old buttons cannot be found or tapped before they are destroyed.
        rect.gameObject.SetActive(false);
        Destroy(rect.gameObject);
    }

    private void BuildGrid(SudokuLevel level)
    {
        Discard(_grid);
        var frame = UiFactory.CreateImage(_field, "Grid", BoxLine);
        _grid = frame.rectTransform;
        UiFactory.Place(_grid, (UiFactory.Width - BoardWidth) / 2f, 0, BoardWidth, BoardWidth);

        int size = level.Size;
        int boxesAcross = size / level.BoxColumns, boxesDown = size / level.BoxRows;
        float cellWidth = (BoardWidth - BoxGap * (boxesAcross + 1) - CellGap * (size - boxesAcross)) / size;
        float cellHeight = (BoardWidth - BoxGap * (boxesDown + 1) - CellGap * (size - boxesDown)) / size;
        float Offset(int index, int perBox, float cell) =>
            BoxGap + index * (cell + CellGap) + index / perBox * (BoxGap - CellGap);

        _cells = new Image[size * size];
        _numbers = new Text[size * size];
        for (int i = 0; i < size * size; i++)
        {
            int cell = i;
            var button = UiFactory.CreateButton(_grid, "Cell" + i, "", ButtonRole.Control);
            UiFactory.Place((RectTransform)button.transform, Offset(i % size, level.BoxColumns, cellWidth),
                Offset(i / size, level.BoxRows, cellHeight), cellWidth, cellHeight);
            button.onClick.AddListener(() => _controller.Select(cell));
            _cells[i] = button.GetComponent<Image>();
            UiFactory.Round(_cells[i], UiSprites.Rounded(), 14f);
            _numbers[i] = UiFactory.CreateText(button.transform, "", Mathf.RoundToInt(cellHeight * 0.6f), ArcadeTheme.Text);
            UiFactory.Stretch(_numbers[i].rectTransform);
        }
    }

    // One button per number, then erase, in one or two rows.
    private void BuildPad(int size)
    {
        var old = _pad.Find("Pad") as RectTransform;
        Discard(old);
        var pad = UiFactory.CreateRect(_pad, "Pad");
        UiFactory.Stretch(pad);

        int count = size + 1;
        int columns = count <= 5 ? count : (count + 1) / 2;
        float width = (1020f - (columns - 1) * 15f) / columns;
        for (int i = 0; i < count; i++)
        {
            int value = i == size ? 0 : i + 1;
            var button = UiFactory.CreateButton(pad, value == 0 ? "EraseButton" : "Number" + value,
                value == 0 ? "ERASE" : value.ToString(), value == 0 ? ButtonRole.Secondary : ButtonRole.Control,
                value == 0 ? 40 : 72);
            UiFactory.Place((RectTransform)button.transform, 30 + i % columns * (width + 15f),
                i / columns * 165f + 10f, width, 150);
            button.onClick.AddListener(() => _controller.Enter(value));
        }
    }

    public void Render()
    {
        var board = _controller.Board;
        int selected = _controller.Selected;
        int chosen = selected >= 0 ? board.Value(selected) : 0;
        for (int i = 0; i < _cells.Length; i++)
        {
            int value = board.Value(i);
            bool conflict = board.HasConflict(i);
            _cells[i].color = i == selected ? ArcadeTheme.Highlight
                : conflict ? ArcadeTheme.Primary
                : chosen != 0 && value == chosen ? ArcadeTheme.Control
                : selected >= 0 && SudokuBoard.SharesUnit(board.Level, selected, i) ? ArcadeTheme.Panel
                : board.IsGiven(i) ? ArcadeTheme.Background : ArcadeTheme.Well;
            _numbers[i].text = value == 0 ? "" : value.ToString();
            // Starting numbers are dark; the player's are lighter, and red when repeated.
            _numbers[i].color = board.IsGiven(i) ? ArcadeTheme.Text : conflict ? Conflict : new Color32(122, 88, 180, 255);
        }

        _level.text = board.Level.Name;
        _left.text = board.EmptyCount.ToString();
        _solved.text = _controller.BestScore.ToString();

        RenderModal(board);
    }

    private void RenderModal(SudokuBoard board)
    {
        // Let the finished grid be seen before the results cover it.
        if (board.IsSolved) _wonAge += Time.unscaledDeltaTime;
        bool showResults = board.IsSolved && _wonAge >= ResultsDelay;

        if (!showResults && !_controller.IsPaused)
        {
            if (_modal.IsOpen) _modal.Hide();
            return;
        }
        if (_modal.IsOpen && _showingOver == showResults) return;

        _showingOver = showResults;
        string solved = _controller.BestScore == 1 ? "1 puzzle solved" : _controller.BestScore + " puzzles solved";
        if (showResults)
            _modal.Show("You did it!", "Solved!", solved, "NEW PUZZLE", false, 0.6f);
        else
            _modal.Show("PAUSED", board.EmptyCount.ToString(), "squares to fill", "KEEP GOING", false, 0f);
    }
}
