using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the board, sliding and popping tiles, and the pause and results screens.</summary>
public class MergeView : MonoBehaviour
{
    private const float Cell = 230f;
    private const float Gap = 20f;
    private const float SlideTime = 0.11f;
    private const float PopTime = 0.18f;
    private const float ResultsDelay = 0.9f;
    private const int BloomExponent = 11; // 2048

    public static readonly Color BoardColor = new Color32(223, 210, 236, 255);
    public static readonly Color EmptyColor = new Color32(236, 226, 244, 255);

    private static readonly Color[] Tiles =
    {
        new Color32(255, 232, 236, 255), new Color32(252, 207, 216, 255), new Color32(250, 190, 168, 255),
        new Color32(250, 214, 140, 255), new Color32(214, 232, 160, 255), new Color32(168, 222, 188, 255),
        new Color32(156, 214, 222, 255), new Color32(168, 200, 244, 255), new Color32(200, 184, 244, 255),
        new Color32(236, 176, 232, 255), new Color32(246, 196, 120, 255)
    };

    private MergeGameController _controller;
    private readonly Image[] _cells = new Image[MergeBoard.CellCount];
    private readonly Text[] _cellText = new Text[MergeBoard.CellCount];
    private readonly Image[] _movers = new Image[MergeBoard.CellCount];
    private readonly Text[] _moverText = new Text[MergeBoard.CellCount];
    private Text _score, _best, _cheer;
    private Button _undo;
    private ArcadeModal _modal;
    private float _age = 10f;
    private float _cheerAge = 10f;
    private bool _bloomed;
    private float _overAge;
    private bool _showingOver;

    public static Color TileColor(int exponent) => Tiles[Mathf.Clamp(exponent - 1, 0, Tiles.Length - 1)];

    public void Build(MergeGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("MergeCanvas");

        // A swipe works anywhere on the screen; the buttons sit on top of it.
        var surface = UiFactory.CreateImage(root, "SwipeArea", ArcadeTheme.Transparent, 0f);
        surface.raycastTarget = true;
        UiFactory.Stretch(surface.rectTransform);
        surface.rectTransform.offsetMin = new Vector2(-1000, -1000);
        surface.rectTransform.offsetMax = new Vector2(1000, 1000);
        surface.gameObject.AddComponent<MergeSwipe>().Swiped += _controller.Swipe;

        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        float side = MergeBoard.Size * Cell + (MergeBoard.Size + 1) * Gap;
        var field = UiFactory.CreateBand(root, "Field", 0.5f, side);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 380);

        UiFactory.Place(UiFactory.CreateText(header, "Merge Garden", 72, ArcadeTheme.Text).rectTransform,
            0, 20, UiFactory.Width, 120);
        _score = UiFactory.CreateStatTile(header, "SCORE", 90, 160, 410, 160, 60);
        _best = UiFactory.CreateStatTile(header, "BEST", 580, 160, 410, 160, 60);

        var board = UiFactory.CreateImage(field, "Board", BoardColor, 40f);
        UiFactory.Place(board.rectTransform, (UiFactory.Width - side) / 2f, 0, side, side);
        for (int i = 0; i < MergeBoard.CellCount; i++)
        {
            var slot = UiFactory.CreateImage(board.transform, "Slot", EmptyColor, 28f);
            UiFactory.Place(slot.rectTransform, Origin(i).x, Origin(i).y, Cell, Cell);
        }
        for (int i = 0; i < MergeBoard.CellCount; i++) MakeTile(board.transform, out _cells[i], out _cellText[i]);
        for (int i = 0; i < MergeBoard.CellCount; i++) MakeTile(board.transform, out _movers[i], out _moverText[i]);

        _cheer = UiFactory.CreateText(board.transform, "Full bloom!", 96, ArcadeTheme.Text);
        UiFactory.Place(_cheer.rectTransform, 0, side / 2f - 60, side, 120);

        UiFactory.Place(UiFactory.CreateText(controls, "Swipe to slide the tiles together", ArcadeTheme.BodySize,
            ArcadeTheme.TextMuted, false).rectTransform, 0, 20, UiFactory.Width, 70);
        _undo = UiFactory.CreateButton(controls, "UndoButton", "UNDO", ButtonRole.Control);
        UiFactory.Place((RectTransform)_undo.transform, 90, 130, 410, 140);
        _undo.onClick.AddListener(_controller.Undo);
        var pause = UiFactory.CreateButton(controls, "PauseButton", "PAUSE", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)pause.transform, 580, 130, 410, 140);
        pause.onClick.AddListener(() => _controller.SetPaused(true));

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.IsOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        _modal.AddChoice("NewGame", () => "NEW GAME", () =>
        {
            _controller.Restart();
            _controller.SetPaused(true);
        });
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
    }

    private static Vector2 Origin(int cell) => new Vector2(
        Gap + cell % MergeBoard.Size * (Cell + Gap), Gap + cell / MergeBoard.Size * (Cell + Gap));

    private static void MakeTile(Transform parent, out Image image, out Text text)
    {
        image = UiFactory.CreateImage(parent, "Tile", Color.white, 28f);
        UiFactory.Place(image.rectTransform, 0, 0, Cell, Cell);
        image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        text = UiFactory.CreateText(image.transform, "", 90, ArcadeTheme.Text);
        UiFactory.Stretch(text.rectTransform);
        image.gameObject.SetActive(false);
    }

    private static void Show(Image tile, Text text, int exponent, Vector2 at, float scale)
    {
        tile.gameObject.SetActive(exponent > 0);
        if (exponent == 0) return;
        tile.color = TileColor(exponent);
        int value = 1 << exponent;
        text.text = value.ToString();
        text.fontSize = value < 100 ? 96 : value < 1000 ? 84 : value < 10000 ? 68 : 54;
        // Tiles are placed by their top-left corner but scale about the centre.
        tile.rectTransform.anchoredPosition = new Vector2(at.x + Cell / 2f, -(at.y + Cell / 2f));
        tile.rectTransform.localScale = Vector3.one * scale;
    }

    public void OnRestart()
    {
        _modal.Hide();
        _age = 10f;
        _overAge = 0f;
        _bloomed = _controller.Board.HighestTile >= BloomExponent;
        _cheerAge = 10f;
    }

    public void OnMove()
    {
        _age = 0f;
        if (!_bloomed && _controller.Board.HighestTile >= BloomExponent)
        {
            _bloomed = true;
            _cheerAge = 0f;
        }
    }

    public void Render()
    {
        var board = _controller.Board;
        bool still = ArcadeFeedback.ReduceMotion;
        _age += Time.unscaledDeltaTime;
        bool sliding = !still && _age < SlideTime;

        for (int i = 0; i < MergeBoard.CellCount; i++)
        {
            _movers[i].gameObject.SetActive(false);
            Show(_cells[i], _cellText[i], board.Cell(i), Origin(i), 1f);
        }

        if (sliding)
        {
            // Show the tiles on their way, and hide the places they are heading for.
            float t = Mathf.SmoothStep(0f, 1f, _age / SlideTime);
            for (int i = 0; i < MergeBoard.CellCount; i++) _cells[i].gameObject.SetActive(false);
            for (int i = 0; i < board.Slides.Count; i++)
            {
                var slide = board.Slides[i];
                Show(_movers[i], _moverText[i], slide.Exponent,
                    Vector2.Lerp(Origin(slide.From), Origin(slide.To), t), 1f);
            }
        }
        else if (!still && board.Slides.Count > 0)
        {
            // Tiles that just joined swell a little, and the new tile grows in.
            float t = Mathf.Clamp01((_age - SlideTime) / PopTime);
            foreach (var slide in board.Slides)
                if (slide.Merged)
                    _cells[slide.To].rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.14f);
            if (board.Spawned >= 0)
                _cells[board.Spawned].rectTransform.localScale = Vector3.one * Mathf.SmoothStep(0.3f, 1f, t);
        }

        _cheerAge += Time.unscaledDeltaTime;
        _cheer.enabled = _cheerAge < 1.5f;
        _score.text = board.Score.ToString();
        _best.text = _controller.BestScore.ToString();
        _undo.interactable = board.CanUndo;

        RenderModal(board);
    }

    private void RenderModal(MergeBoard board)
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
        string score = board.Score.ToString();
        if (showResults)
            _modal.Show("GREAT JOB!", score, "biggest tile  " + (1 << board.HighestTile), "PLAY AGAIN",
                _controller.IsNewBest, 0.6f);
        else
            _modal.Show("PAUSED", score, "Best  " + _controller.BestScore, "KEEP GOING", false, 0f);
    }
}
