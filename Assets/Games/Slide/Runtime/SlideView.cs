using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the tray of tiles, the counters and the pause and results screens.</summary>
public class SlideView : MonoBehaviour
{
    private const float TrayWidth = 1020f;
    private const float Gap = 14f;
    private const float SlideSpeed = 3500f;
    private const float ResultsDelay = 0.8f;

    private SlideGameController _controller;
    private RectTransform _field, _tray;
    // Indexed by tile number, so each tile keeps its object while it moves.
    private RectTransform[] _tiles;
    private Image[] _faces;
    private float _cell;
    private Text _moves, _best, _size;
    private ArcadeModal _modal;
    private bool _showingOver, _placed;
    private float _wonAge;

    public void Build(SlideGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("SlideCanvas");
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        _field = UiFactory.CreateBand(root, "Field", 0.5f, TrayWidth);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 320);

        UiFactory.Place(UiFactory.CreateText(header, "Number Slide", 72, ArcadeTheme.Text).rectTransform,
            0, 20, UiFactory.Width, 120);
        _size = UiFactory.CreateStatTile(header, "SIZE", 90, 160, 280, 160, 60);
        _moves = UiFactory.CreateStatTile(header, "MOVES", 400, 160, 280, 160, 60);
        _best = UiFactory.CreateStatTile(header, "BEST", 710, 160, 280, 160, 60);

        UiFactory.Place(UiFactory.CreateText(controls, "Put the numbers in order", ArcadeTheme.BodySize,
            ArcadeTheme.TextMuted, false).rectTransform, 0, 20, UiFactory.Width, 70);
        var pause = UiFactory.CreateButton(controls, "PauseButton", "PAUSE", ButtonRole.Control);
        UiFactory.Place((RectTransform)pause.transform, 290, 130, 500, 140);
        pause.onClick.AddListener(() => _controller.SetPaused(true));

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.IsOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        _modal.AddChoice("SizeChoice", () => "SIZE: " + Label(_controller.Size), _controller.NextSize);
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
    }

    private static string Label(int size) => size + "x" + size;

    public void OnRestart()
    {
        _modal.Hide();
        _wonAge = 0f;
        _placed = false;
        BuildTray(_controller.Board.Size);
    }

    private void BuildTray(int size)
    {
        if (_tray != null)
        {
            _tray.gameObject.SetActive(false);
            Destroy(_tray.gameObject);
        }

        var tray = UiFactory.CreateImage(_field, "Tray", ArcadeTheme.Panel, 48f);
        _tray = tray.rectTransform;
        UiFactory.Place(_tray, (UiFactory.Width - TrayWidth) / 2f, 0, TrayWidth, TrayWidth);
        _cell = (TrayWidth - Gap * (size + 1)) / size;

        _tiles = new RectTransform[size * size];
        _faces = new Image[size * size];
        for (int n = 1; n < size * size; n++)
        {
            int number = n;
            var button = UiFactory.CreateButton(_tray, "Tile" + n, "", ButtonRole.Control);
            UiFactory.Place((RectTransform)button.transform, 0, 0, _cell, _cell);
            // The tile moves itself, which the press squash would fight.
            Destroy(button.GetComponent<PressFeedback>());
            button.onClick.AddListener(() => TapNumber(number));
            _tiles[n] = (RectTransform)button.transform;
            _faces[n] = button.GetComponent<Image>();
            UiFactory.Stretch(UiFactory.CreateText(button.transform, n.ToString(),
                Mathf.RoundToInt(_cell * 0.42f), ArcadeTheme.Text).rectTransform);
        }
    }

    private void TapNumber(int number)
    {
        var board = _controller.Board;
        for (int cell = 0; cell < board.Size * board.Size; cell++)
            if (board.Tile(cell) == number)
            {
                _controller.Tap(cell);
                return;
            }
    }

    public void Render()
    {
        var board = _controller.Board;
        bool still = ArcadeFeedback.ReduceMotion || !_placed;
        for (int cell = 0; cell < board.Size * board.Size; cell++)
        {
            int number = board.Tile(cell);
            if (number == 0) continue;
            var target = new Vector2(Gap + cell % board.Size * (_cell + Gap), -(Gap + cell / board.Size * (_cell + Gap)));
            var tile = _tiles[number];
            tile.anchoredPosition = still
                ? target
                : Vector2.MoveTowards(tile.anchoredPosition, target, SlideSpeed * Time.unscaledDeltaTime);
            // Tiles already in their place turn pink, to show progress.
            _faces[number].color = number == cell + 1 ? ArcadeTheme.Primary : ArcadeTheme.Control;
        }
        _placed = true;

        _size.text = Label(board.Size);
        _moves.text = board.Moves.ToString();
        _best.text = _controller.BestScore == 0 ? "-" : _controller.BestScore.ToString();

        RenderModal(board);
    }

    private void RenderModal(SlideBoard board)
    {
        // Let the finished board be seen before the results cover it.
        if (board.IsSolved) _wonAge += Time.unscaledDeltaTime;
        bool showResults = board.IsSolved && _wonAge >= ResultsDelay;

        if (!showResults && !_controller.IsPaused)
        {
            if (_modal.IsOpen) _modal.Hide();
            return;
        }
        if (_modal.IsOpen && _showingOver == showResults) return;

        _showingOver = showResults;
        string moves = board.Moves == 1 ? "1 move" : board.Moves + " moves";
        if (showResults)
            _modal.Show("You did it!", moves, "All in order", "PLAY AGAIN", _controller.IsNewBest, 0.6f);
        else
            _modal.Show("PAUSED", moves, "so far", "KEEP GOING", false, 0f);
    }
}
