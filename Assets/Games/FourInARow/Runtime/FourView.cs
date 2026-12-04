using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the rack, falling discs and the pause and results screens.</summary>
public class FourView : MonoBehaviour
{
    private const float Cell = 146f;
    private const float Disc = 124f;
    private const float Inset = 14f;
    private const float FallSpeed = 3200f;
    private const float ResultsDelay = 1.1f;

    private static readonly Color Rack = new Color32(176, 196, 236, 255);

    private FourGameController _controller;
    private Image[,] _discs;
    private Image[,] _rings;
    private Image[,] _dots;
    private Text _turn, _won, _mode;
    private Image _turnDisc;
    private ArcadeModal _modal;
    private bool _showingOver;
    private float _overAge;
    private int _fallColumn = -1, _fallRow;
    private float _fall;

    public static Color PlayerColor(int player) => player == 1 ? ArcadeTheme.Primary : ArcadeTheme.Highlight;

    public void Build(FourGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("FourCanvas");
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        float width = FourBoard.Columns * Cell + Inset * 2, height = FourBoard.Rows * Cell + Inset * 2;
        var field = UiFactory.CreateBand(root, "Field", 0.5f, height);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 320);

        UiFactory.Place(UiFactory.CreateText(header, "Four in a Row", 72, ArcadeTheme.Text).rectTransform,
            0, 20, UiFactory.Width, 120);
        _mode = UiFactory.CreateStatTile(header, "PLAYING", 90, 160, 580, 160, 52);
        _won = UiFactory.CreateStatTile(header, "WON", 710, 160, 280, 160, 60);

        var rack = UiFactory.CreateImage(field, "Rack", Rack, 48f);
        UiFactory.Place(rack.rectTransform, (UiFactory.Width - width) / 2f, 0, width, height);
        BuildRack(rack.rectTransform);

        _turnDisc = Circle(controls, "TurnDisc", ArcadeTheme.Primary, 80);
        UiFactory.Place(_turnDisc.rectTransform, 120, 10, 80, 80);
        _turn = UiFactory.CreateText(controls, "", 56, ArcadeTheme.Text);
        UiFactory.Place(_turn.rectTransform, 220, 10, 640, 80);
        var pause = UiFactory.CreateButton(controls, "PauseButton", "PAUSE", ButtonRole.Control);
        UiFactory.Place((RectTransform)pause.transform, 290, 130, 500, 140);
        pause.onClick.AddListener(() => _controller.SetPaused(true));

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.IsOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        // Changing who is playing starts a new game.
        _modal.AddChoice("ModeChoice", () => ModeName(_controller.Mode), _controller.NextMode);
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
    }

    private static string ModeName(FourMode mode) =>
        mode == FourMode.Easy ? "EASY" : mode == FourMode.Smart ? "SMART" : "2 PLAYERS";

    private static Image Circle(Transform parent, string name, Color color, float size) =>
        UiFactory.CreateImage(parent, name, color, size / 2f);

    // Each column is one tall button, so a tap anywhere in it drops a disc there.
    private void BuildRack(RectTransform rack)
    {
        _discs = new Image[FourBoard.Columns, FourBoard.Rows];
        _rings = new Image[FourBoard.Columns, FourBoard.Rows];
        _dots = new Image[FourBoard.Columns, FourBoard.Rows];
        for (int x = 0; x < FourBoard.Columns; x++)
        {
            int column = x;
            var button = UiFactory.CreateButton(rack, "Column" + x, "", ButtonRole.Control);
            UiFactory.Place((RectTransform)button.transform, Inset + x * Cell, Inset, Cell, FourBoard.Rows * Cell);
            button.GetComponent<Image>().color = ArcadeTheme.Transparent;
            // Squashing a whole column would look broken.
            Destroy(button.GetComponent<PressFeedback>());
            button.onClick.AddListener(() => _controller.Choose(column));

            // All holes first, so a falling disc passes in front of them.
            for (int y = 0; y < FourBoard.Rows; y++)
            {
                var hole = Circle(button.transform, "Hole", ArcadeTheme.Background, Disc);
                UiFactory.Place(hole.rectTransform, (Cell - Disc) / 2f, RowTop(y), Disc, Disc);
            }

            for (int y = 0; y < FourBoard.Rows; y++)
            {
                var disc = Circle(button.transform, "Disc", Color.white, Disc);
                UiFactory.Place(disc.rectTransform, (Cell - Disc) / 2f, RowTop(y), Disc, Disc);
                _discs[x, y] = disc;

                // The second player's discs also carry a dot, so color is not the only difference.
                var dot = Circle(disc.transform, "Dot", ArcadeTheme.Well, 44);
                dot.rectTransform.sizeDelta = new Vector2(44, 44);
                _dots[x, y] = dot;

                var ring = Circle(disc.transform, "Ring", ArcadeTheme.Text, Disc);
                UiFactory.Round(ring, UiSprites.Ring(0.16f), Disc / 2f);
                UiFactory.Stretch(ring.rectTransform);
                _rings[x, y] = ring;
            }
        }
    }

    private static float RowTop(int row) => (FourBoard.Rows - 1 - row) * Cell + (Cell - Disc) / 2f;

    public void OnRestart()
    {
        _modal.Hide();
        _overAge = 0f;
        _fallColumn = -1;
    }

    public void OnDrop(int column)
    {
        int row = FourBoard.Rows - 1;
        while (row > 0 && _controller.Board.Cell(column, row) == 0) row--;
        _fallColumn = column;
        _fallRow = row;
        _fall = 0f;
    }

    public void Render()
    {
        var board = _controller.Board;
        _fall += Time.unscaledDeltaTime * FallSpeed;
        for (int x = 0; x < FourBoard.Columns; x++)
            for (int y = 0; y < FourBoard.Rows; y++)
            {
                int player = board.Cell(x, y);
                var disc = _discs[x, y];
                disc.enabled = player != 0;
                disc.color = PlayerColor(player);
                _dots[x, y].enabled = player == 2;
                _rings[x, y].enabled = false;

                float top = RowTop(y);
                if (x == _fallColumn && y == _fallRow && !ArcadeFeedback.ReduceMotion)
                    top = Mathf.Min(top, RowTop(FourBoard.Rows - 1) + _fall);
                disc.rectTransform.anchoredPosition = new Vector2((Cell - Disc) / 2f, -top);
            }
        foreach (var (column, row) in board.WinningLine) _rings[column, row].enabled = true;

        _mode.text = ModeName(_controller.Mode);
        _won.text = _controller.BestScore.ToString();
        _turnDisc.color = PlayerColor(board.IsOver && board.Winner != 0 ? board.Winner : board.Current);
        _turn.text = board.IsOver ? Result(board) : TurnText(board);

        RenderModal(board);
    }

    private string TurnText(FourBoard board)
    {
        if (_controller.Mode == FourMode.TwoPlayers) return board.Current == 1 ? "Pink's turn" : "Yellow's turn";
        return board.Current == 1 ? "Your turn" : "Thinking...";
    }

    private string Result(FourBoard board)
    {
        if (board.Winner == 0) return "It's a draw!";
        if (_controller.Mode == FourMode.TwoPlayers) return board.Winner == 1 ? "Pink wins!" : "Yellow wins!";
        return board.Winner == 1 ? "You win!" : "Good game!";
    }

    private void RenderModal(FourBoard board)
    {
        // Let the winning line be seen before the results cover it.
        if (board.IsOver) _overAge += Time.unscaledDeltaTime;
        bool showResults = board.IsOver && _overAge >= ResultsDelay;

        if (!showResults && !_controller.IsPaused)
        {
            if (_modal.IsOpen) _modal.Hide();
            return;
        }
        if (_modal.IsOpen && _showingOver == showResults) return;

        _showingOver = showResults;
        string discs = board.MoveCount.ToString();
        if (showResults)
            _modal.Show(Result(board), discs, "discs played", "PLAY AGAIN", false, 0.6f);
        else
            _modal.Show("PAUSED", discs, "discs played", "KEEP GOING", false, 0f);
    }
}
