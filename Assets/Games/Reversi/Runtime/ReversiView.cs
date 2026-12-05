using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the board, turning discs and the pause and results screens.</summary>
public class ReversiView : MonoBehaviour
{
    private const float Cell = 128f;
    private const float Disc = 108f;
    private const float Inset = 14f;
    private const float FlipTime = 0.3f;
    private const float ResultsDelay = 1.4f;

    public static readonly Color BoardColor = new Color32(170, 214, 190, 255);
    public static readonly Color SquareColor = new Color32(206, 236, 218, 255);
    private static readonly Color Hint = new Color32(74, 62, 86, 80);

    private ReversiGameController _controller;
    private readonly Image[] _discs = new Image[ReversiBoard.CellCount];
    private readonly GameObject[] _dots = new GameObject[ReversiBoard.CellCount];
    private readonly GameObject[] _hints = new GameObject[ReversiBoard.CellCount];
    private readonly GameObject[] _marks = new GameObject[ReversiBoard.CellCount];
    private Text _turn, _mode, _won, _pink, _yellow;
    private Image _turnDisc;
    private ArcadeModal _modal;
    private List<int> _turning = new List<int>();
    private float _flipAge = 10f;
    private float _overAge;
    private bool _showingOver;

    public static Color PlayerColor(int player) => player == 1 ? ArcadeTheme.Primary : ArcadeTheme.Highlight;

    public void Build(ReversiGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("ReversiCanvas");
        float side = ReversiBoard.Size * Cell + Inset * 2;
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        var field = UiFactory.CreateBand(root, "Field", 0.5f, side);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 380);

        UiFactory.Place(UiFactory.CreateText(header, "Reversi", 72, ArcadeTheme.Text).rectTransform,
            0, 20, UiFactory.Width, 120);
        _mode = UiFactory.CreateStatTile(header, "PLAYING", 90, 160, 580, 160, 52);
        _won = UiFactory.CreateStatTile(header, "WON", 710, 160, 280, 160, 60);

        var board = UiFactory.CreateImage(field, "Board", BoardColor, 32f);
        UiFactory.Place(board.rectTransform, (UiFactory.Width - side) / 2f, 0, side, side);
        BuildCells(board.rectTransform);

        _pink = UiFactory.CreateStatTile(controls, "PINK", 90, 0, 280, 150, 60);
        _yellow = UiFactory.CreateStatTile(controls, "YELLOW", 710, 0, 280, 150, 60);
        _turnDisc = Circle(controls, "TurnDisc", ArcadeTheme.Primary, 70);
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

    private static string ModeName(ReversiMode mode) =>
        mode == ReversiMode.Easy ? "EASY" : mode == ReversiMode.Smart ? "SMART" : "2 PLAYERS";

    private static Image Circle(Transform parent, string name, Color color, float size) =>
        UiFactory.CreateImage(parent, name, color, size / 2f);

    // A circle in the middle of its parent.
    private static GameObject Spot(Transform parent, string name, Color color, float size)
    {
        var spot = Circle(parent, name, color, size);
        var rect = spot.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        return spot.gameObject;
    }

    private void BuildCells(RectTransform board)
    {
        for (int i = 0; i < ReversiBoard.CellCount; i++)
        {
            int cell = i;
            var button = UiFactory.CreateButton(board, "Cell" + i, "", ButtonRole.Control);
            UiFactory.Place((RectTransform)button.transform,
                Inset + i % ReversiBoard.Size * Cell + 3, Inset + i / ReversiBoard.Size * Cell + 3, Cell - 6, Cell - 6);
            button.GetComponent<Image>().color = SquareColor;
            button.onClick.AddListener(() => _controller.Choose(cell));

            _hints[i] = Spot(button.transform, "Hint", Hint, 28);
            var disc = Spot(button.transform, "Disc", Color.white, Disc);
            _discs[i] = disc.GetComponent<Image>();
            // The second player's discs also carry a dot, so color is not the only difference.
            _dots[i] = Spot(disc.transform, "Dot", ArcadeTheme.Well, 40);
            // A ring round the disc just played.
            var mark = Spot(disc.transform, "Mark", ArcadeTheme.Text, Disc);
            UiFactory.Round(mark.GetComponent<Image>(), UiSprites.Ring(0.12f), Disc / 2f);
            _marks[i] = mark;
        }
    }

    public void OnRestart()
    {
        _modal.Hide();
        _turning.Clear();
        _flipAge = 10f;
        _overAge = 0f;
    }

    public void OnPlay(int cell, List<int> flips)
    {
        _turning = flips;
        _flipAge = 0f;
    }

    public void Render()
    {
        var board = _controller.Board;
        _flipAge += Time.unscaledDeltaTime;
        bool flipping = _flipAge < FlipTime && !ArcadeFeedback.ReduceMotion;
        bool hints = !board.IsOver && !_controller.IsComputerTurn;
        for (int i = 0; i < ReversiBoard.CellCount; i++)
        {
            int player = board.Cell(i);
            float width = 1f;
            // A turning disc narrows in its old color and widens in its new one.
            if (flipping && _turning.Contains(i))
            {
                float t = _flipAge / FlipTime;
                width = Mathf.Abs(1f - 2f * t);
                if (t < 0.5f) player = 3 - player;
            }
            _discs[i].gameObject.SetActive(player != 0);
            _discs[i].color = PlayerColor(player);
            _discs[i].rectTransform.localScale = new Vector3(width, 1f, 1f);
            _dots[i].SetActive(player == 2);
            _marks[i].SetActive(i == _controller.LastMove);
            _hints[i].SetActive(hints && board.CanPlay(i));
        }

        _mode.text = ModeName(_controller.Mode);
        _won.text = _controller.BestScore.ToString();
        _pink.text = board.Count(1).ToString();
        _yellow.text = board.Count(2).ToString();
        _turnDisc.color = PlayerColor(board.IsOver && board.Winner != 0 ? board.Winner : board.Current);
        _turn.text = board.IsOver ? Result(board) : TurnText(board);

        RenderModal(board);
    }

    private string TurnText(ReversiBoard board)
    {
        bool two = _controller.Mode == ReversiMode.TwoPlayers;
        // After a pass the same player goes again.
        if (board.Passed)
        {
            if (two) return board.Current == 1 ? "Pink again!" : "Yellow again!";
            return board.Current == 1 ? "You again!" : "No move for you";
        }
        if (two) return board.Current == 1 ? "Pink's turn" : "Yellow's turn";
        return board.Current == 1 ? "Your turn" : "Thinking...";
    }

    private string Result(ReversiBoard board)
    {
        if (board.Winner == 0) return "It's a draw!";
        if (_controller.Mode == ReversiMode.TwoPlayers) return board.Winner == 1 ? "Pink wins!" : "Yellow wins!";
        return board.Winner == 1 ? "You win!" : "Good game!";
    }

    private void RenderModal(ReversiBoard board)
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
            _modal.Show(Result(board), score, "pink - yellow", "PLAY AGAIN", false, 0.6f);
        else
            _modal.Show("PAUSED", score, "pink - yellow", "KEEP GOING", false, 0f);
    }
}
