using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the board and pieces, and the pause and results screens.</summary>
public class CheckersView : MonoBehaviour
{
    private const float Cell = 120f;
    private const float Piece = 96f;
    private const float Inset = 12f;
    private const float ResultsDelay = 1.2f;

    public static readonly Color LightColor = new Color32(246, 236, 218, 255);
    public static readonly Color DarkColor = new Color32(188, 172, 214, 255);
    private static readonly Color Selected = new Color32(246, 210, 108, 255);
    private static readonly Color Trail = new Color32(214, 200, 240, 255);
    private static readonly Color Hint = new Color32(74, 62, 86, 90);

    private CheckersGameController _controller;
    private readonly Image[] _squares = new Image[CheckersBoard.CellCount];
    private readonly Image[] _pieces = new Image[CheckersBoard.CellCount];
    private readonly GameObject[] _dots = new GameObject[CheckersBoard.CellCount];
    private readonly GameObject[] _crowns = new GameObject[CheckersBoard.CellCount];
    private readonly GameObject[] _hints = new GameObject[CheckersBoard.CellCount];
    private Text _turn, _mode, _won, _pink, _yellow;
    private Image _turnDisc;
    private ArcadeModal _modal;
    private float _overAge;
    private bool _showingOver;

    public static Color PlayerColor(int piece) =>
        CheckersBoard.Owner(piece) == 1 ? ArcadeTheme.Primary : ArcadeTheme.Highlight;

    public void Build(CheckersGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("CheckersCanvas");
        float side = CheckersBoard.Size * Cell + Inset * 2;
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        var field = UiFactory.CreateBand(root, "Field", 0.5f, side);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 380);

        UiFactory.Place(UiFactory.CreateText(header, "Checkers", 72, ArcadeTheme.Text).rectTransform,
            0, 20, UiFactory.Width, 120);
        _mode = UiFactory.CreateStatTile(header, "PLAYING", 90, 160, 580, 160, 52);
        _won = UiFactory.CreateStatTile(header, "WON", 710, 160, 280, 160, 60);

        var board = UiFactory.CreateImage(field, "Board", LightColor, 36f);
        UiFactory.Place(board.rectTransform, (UiFactory.Width - side) / 2f, 0, side, side);
        BuildCells(board.rectTransform);

        _pink = UiFactory.CreateStatTile(controls, "PINK", 90, 0, 280, 150, 60);
        _yellow = UiFactory.CreateStatTile(controls, "YELLOW", 710, 0, 280, 150, 60);
        _turnDisc = UiFactory.CreateImage(controls, "TurnDisc", ArcadeTheme.Primary, 35f);
        UiFactory.Place(_turnDisc.rectTransform, 505, 0, 70, 70);
        _turn = UiFactory.CreateText(controls, "", 44, ArcadeTheme.Text);
        UiFactory.Place(_turn.rectTransform, 380, 80, 320, 70);
        var pause = UiFactory.CreateButton(controls, "PauseButton", "PAUSE", ButtonRole.Control);
        UiFactory.Place((RectTransform)pause.transform, 290, 190, 500, 140);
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

    private static string ModeName(CheckersMode mode) =>
        mode == CheckersMode.Easy ? "EASY" : mode == CheckersMode.Smart ? "SMART" : "2 PLAYERS";

    // A circle in the middle of its parent.
    private static GameObject Spot(Transform parent, string name, Color color, float size)
    {
        var spot = UiFactory.CreateImage(parent, name, color, size / 2f);
        var rect = spot.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        return spot.gameObject;
    }

    private void BuildCells(RectTransform board)
    {
        for (int i = 0; i < CheckersBoard.CellCount; i++)
        {
            if (!CheckersBoard.IsDark(i)) continue;
            int cell = i;
            var button = UiFactory.CreateButton(board, "Cell" + i, "", ButtonRole.Control);
            UiFactory.Place((RectTransform)button.transform,
                Inset + i % CheckersBoard.Size * Cell, Inset + i / CheckersBoard.Size * Cell, Cell, Cell);
            _squares[i] = button.GetComponent<Image>();
            // Squares do not squash when pressed; the piece on them is what moves.
            Destroy(button.GetComponent<PressFeedback>());
            button.onClick.AddListener(() => _controller.Choose(cell));

            _hints[i] = Spot(button.transform, "Hint", Hint, 32);
            var piece = Spot(button.transform, "Piece", Color.white, Piece);
            _pieces[i] = piece.GetComponent<Image>();
            // The second player's pieces also carry a dot, so color is not the only difference.
            _dots[i] = Spot(piece.transform, "Dot", ArcadeTheme.Well, 32);
            // A king has a ring round its edge.
            var crown = Spot(piece.transform, "Crown", ArcadeTheme.Text, Piece - 16);
            UiFactory.Round(crown.GetComponent<Image>(), UiSprites.Ring(0.14f), (Piece - 16) / 2f);
            _crowns[i] = crown;
        }
    }

    public void OnRestart()
    {
        _modal.Hide();
        _overAge = 0f;
    }

    public void Render()
    {
        var board = _controller.Board;
        var steps = board.Steps();
        bool mine = !board.IsOver && !_controller.IsComputerTurn && !_controller.IsPaused;
        for (int i = 0; i < CheckersBoard.CellCount; i++)
        {
            if (!CheckersBoard.IsDark(i)) continue;
            int piece = board.Cell(i);
            _squares[i].color = i == _controller.Selected ? Selected
                : i == _controller.LastTo || i == _controller.LastFrom ? Trail : DarkColor;
            _pieces[i].gameObject.SetActive(piece != 0);
            _pieces[i].color = PlayerColor(piece);
            _dots[i].SetActive(CheckersBoard.Owner(piece) == 2);
            _crowns[i].SetActive(CheckersBoard.IsKing(piece));
            _hints[i].SetActive(mine && _controller.Selected >= 0 &&
                                steps.Exists(s => s.From == _controller.Selected && s.To == i));
        }

        _mode.text = ModeName(_controller.Mode);
        _won.text = _controller.BestScore.ToString();
        _pink.text = board.Count(1).ToString();
        _yellow.text = board.Count(2).ToString();
        _turnDisc.color = PlayerColor(board.IsOver && board.Winner != 0 ? board.Winner : board.Current);
        _turn.text = board.IsOver ? Result(board) : TurnText(board, steps);

        RenderModal(board);
    }

    private string TurnText(CheckersBoard board, System.Collections.Generic.List<CheckersStep> steps)
    {
        bool jump = steps.Count > 0 && steps[0].IsJump;
        bool two = _controller.Mode == CheckersMode.TwoPlayers;
        if (two) return (board.Current == 1 ? "Pink" : "Yellow") + (jump ? ": jump!" : "'s turn");
        if (board.Current == 2) return "Thinking...";
        return jump ? "Your turn: jump!" : "Your turn";
    }

    private string Result(CheckersBoard board)
    {
        if (board.Winner == 0) return "It's a draw!";
        if (_controller.Mode == CheckersMode.TwoPlayers) return board.Winner == 1 ? "Pink wins!" : "Yellow wins!";
        return board.Winner == 1 ? "You win!" : "Good game!";
    }

    private void RenderModal(CheckersBoard board)
    {
        // Let the final board be seen before the results cover it.
        if (board.IsOver) _overAge += Time.unscaledDeltaTime;
        bool showResults = board.IsOver && _overAge >= ResultsDelay;
        if (!showResults && !_controller.IsPaused)
        {
            if (_modal.IsOpen) _modal.Hide();
            return;
        }
        if (_modal.IsOpen && _showingOver == showResults) return;

        _showingOver = showResults;
        string score = board.Count(1) + " - " + board.Count(2);
        if (showResults)
            _modal.Show(Result(board), score, "pink - yellow pieces left", "PLAY AGAIN", false, 0.6f);
        else
            _modal.Show("PAUSED", score, "pink - yellow pieces", "KEEP GOING", false, 0f);
    }
}
