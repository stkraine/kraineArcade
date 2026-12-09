using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the board of cards, the counters and the pause and results screens.</summary>
public class MemoryView : MonoBehaviour
{
    private const float FlipSeconds = 0.18f;
    private const float ResultsDelay = 0.7f;
    private const float ResultsInputDelay = 0.6f;

    private class Card
    {
        public RectTransform Face;
        public Image Back, Star, Picture, Ring;
        public bool ShowsFront;
        public float Age;
    }

    private MemoryGameController _controller;
    private RectTransform _field, _board;
    private Card[] _cards;
    private Text _title, _moves, _pairs, _best;
    private ArcadeModal _modal;
    private bool _showingOver;
    private float _wonAge;

    public void Build(MemoryGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("MemoryCanvas");
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        _field = UiFactory.CreateBand(root, "Field", 0.5f, 1250);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 240);

        _title = UiFactory.CreateText(header, "Memory Match", 72, ArcadeTheme.Text);
        UiFactory.Place(_title.rectTransform, 0, 20, UiFactory.Width, 120);
        _moves = UiFactory.CreateStatTile(header, "MOVES", 90, 160, 280, 160, 60);
        _pairs = UiFactory.CreateStatTile(header, "PAIRS", 400, 160, 280, 160, 60);
        _best = UiFactory.CreateStatTile(header, "BEST", 710, 160, 280, 160, 60);

        var pause = UiFactory.CreateButton(controls, "PauseButton", "PAUSE", ButtonRole.Control);
        UiFactory.Place((RectTransform)pause.transform, 290, 40, 500, 140);
        pause.onClick.AddListener(() => _controller.SetPaused(true));

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.IsOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        // Changing the number of pairs deals a new board.
        _modal.AddChoice("PairsChoice", () => "PAIRS: " + _controller.Pairs, _controller.NextPairs);
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
    }

    public void OnRestart()
    {
        _modal.Hide();
        _wonAge = 0f;
        Deal();
    }

    private void Deal()
    {
        if (_board != null)
        {
            _board.gameObject.SetActive(false);
            Destroy(_board.gameObject);
        }

        int count = _controller.Game.CardCount;
        int columns = count <= 12 ? 3 : 4;
        int rows = count / columns;
        float size = columns == 3 ? 280f : 226f;
        float gap = columns == 3 ? 30f : 24f;
        float width = columns * size + (columns - 1) * gap;
        float height = rows * size + (rows - 1) * gap;

        _board = UiFactory.CreateRect(_field, "Board");
        UiFactory.Place(_board, (UiFactory.Width - width) / 2f, (_field.sizeDelta.y - height) / 2f, width, height);

        _cards = new Card[count];
        for (int i = 0; i < count; i++)
            _cards[i] = CreateCard(i, i % columns * (size + gap), i / columns * (size + gap), size);
    }

    private Card CreateCard(int index, float x, float y, float size)
    {
        var button = UiFactory.CreateButton(_board, "Card" + index, "", ButtonRole.Control);
        UiFactory.Place((RectTransform)button.transform, x, y, size, size);
        button.GetComponent<Image>().color = ArcadeTheme.Transparent;
        button.onClick.AddListener(() => _controller.Tap(index));

        var card = new Card { Age = FlipSeconds };
        // The face flips inside the button, so the touch area never moves.
        card.Face = UiFactory.CreateRect(button.transform, "Face");
        UiFactory.Stretch(card.Face);

        var shadow = UiFactory.CreateImage(card.Face, "Shadow", ArcadeTheme.Shadow, ArcadeTheme.CardRadius);
        UiFactory.Place(shadow.rectTransform, 0, 10, size, size);
        card.Back = UiFactory.CreateImage(card.Face, "Back", ArcadeTheme.Secondary, ArcadeTheme.CardRadius);
        UiFactory.Stretch(card.Back.rectTransform);

        card.Star = UiFactory.CreateIcon(card.Face, MemoryArt.Star(), size * 0.34f);
        card.Star.color = ArcadeTheme.Background;
        card.Picture = UiFactory.CreateIcon(card.Face, MemoryArt.Picture(_controller.Game.Picture(index)), size * 0.76f);
        card.Picture.color = Color.white;

        card.Ring = UiFactory.CreateImage(card.Face, "Ring", ArcadeTheme.Control, 0f);
        UiFactory.Round(card.Ring, UiSprites.Ring(0.18f), ArcadeTheme.CardRadius);
        UiFactory.Stretch(card.Ring.rectTransform);

        Paint(card, false, false);
        return card;
    }

    private static void Paint(Card card, bool front, bool matched)
    {
        card.Back.color = front ? ArcadeTheme.Well : ArcadeTheme.Secondary;
        card.Star.enabled = !front;
        card.Picture.enabled = front;
        card.Ring.enabled = matched;
    }

    public void Render()
    {
        var game = _controller.Game;
        // Pausing hides the cards, so it cannot be used for a longer look.
        bool peek = _controller.IsPreviewing && !_controller.IsPaused;
        _title.text = _controller.IsPreviewing ? "Look carefully!" : "Memory Match";
        for (int i = 0; i < _cards.Length; i++)
        {
            var card = _cards[i];
            var state = game.State(i);
            bool front = peek || state != CardState.FaceDown;
            if (front != card.ShowsFront)
            {
                card.ShowsFront = front;
                card.Age = 0f;
            }

            // Squash to an edge, swap sides, then open out again.
            card.Age = Mathf.Min(FlipSeconds, card.Age + Time.unscaledDeltaTime);
            float t = ArcadeFeedback.ReduceMotion ? 1f : card.Age / FlipSeconds;
            card.Face.localScale = new Vector3(Mathf.Max(0.04f, Mathf.Abs(t * 2f - 1f)), 1f, 1f);
            Paint(card, t < 0.5f ? !front : front, state == CardState.Matched);
        }

        _moves.text = game.Moves.ToString();
        _pairs.text = game.Found + " / " + game.Pairs;
        _best.text = _controller.BestScore == 0 ? "-" : _controller.BestScore.ToString();

        RenderModal(game);
    }

    private void RenderModal(MemoryGame game)
    {
        // Let the last pair be seen before the results cover it.
        if (game.IsWon) _wonAge += Time.unscaledDeltaTime;
        bool showResults = game.IsWon && _wonAge >= ResultsDelay;

        if (!showResults && !_controller.IsPaused)
        {
            if (_modal.IsOpen) _modal.Hide();
            return;
        }
        if (_modal.IsOpen && _showingOver == showResults) return;

        _showingOver = showResults;
        string moves = game.Moves == 1 ? "1 move" : game.Moves + " moves";
        if (showResults)
            _modal.Show("You did it!", moves, "All " + game.Pairs + " pairs found", "PLAY AGAIN",
                _controller.IsNewBest, ResultsInputDelay);
        else
            _modal.Show("PAUSED", moves, game.Found + " of " + game.Pairs + " pairs found", "KEEP GOING", false, 0f);
    }
}
