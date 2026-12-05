using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the table. Each of the 52 cards is one button that is moved from pile to pile.</summary>
public class SolitaireView : MonoBehaviour
{
    private const float CardWidth = 142f, CardHeight = 196f;
    private const float Gap = (UiFactory.Width - 7 * CardWidth) / 8f;
    private const float ColumnsTop = 232f;
    private const float HiddenStep = 28f, ShownStep = 60f, WasteStep = 66f;
    private const float ResultsDelay = 0.9f;

    private SolitaireGameController _controller;
    private readonly Image[] _cards = new Image[52];
    private readonly Image[] _faces = new Image[52];
    private readonly GameObject[] _fronts = new GameObject[52];
    private readonly GameObject[] _backs = new GameObject[52];
    private Text _moves, _won;
    private Button _undo, _finish;
    private ArcadeModal _modal;
    private float _overAge;
    private bool _showingOver;

    public void Build(SolitaireGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("SolitaireCanvas");
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        var table = UiFactory.CreateRect(root, "Table");
        UiFactory.Place(table, 0, 350, UiFactory.Width, 1320);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 200);

        UiFactory.Place(UiFactory.CreateText(header, "Solitaire", 72, ArcadeTheme.Text).rectTransform,
            0, 20, UiFactory.Width, 120);
        _moves = UiFactory.CreateStatTile(header, "MOVES", 180, 160, 340, 160, 60);
        _won = UiFactory.CreateStatTile(header, "WON", 560, 160, 340, 160, 60);

        BuildTable(table);

        _undo = Control(controls, "UndoButton", "UNDO", 40, ButtonRole.Control, _controller.Undo);
        _finish = Control(controls, "FinishButton", "FINISH", 390, ButtonRole.Primary, _controller.Finish);
        Control(controls, "PauseButton", "PAUSE", 740, ButtonRole.Secondary, () => _controller.SetPaused(true));

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.IsOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        // Changing how many cards are turned deals a new game.
        _modal.AddChoice("DrawChoice", () => _controller.DrawThree ? "DRAW: 3" : "DRAW: 1", _controller.ToggleDraw);
        _modal.AddChoice("NewDeal", () => "NEW DEAL", () => _controller.Restart());
    }

    private static Button Control(Transform parent, string name, string label, float x, ButtonRole role,
                                  UnityEngine.Events.UnityAction action)
    {
        var button = UiFactory.CreateButton(parent, name, label, role);
        UiFactory.Place((RectTransform)button.transform, x, 20, 300, 140);
        button.onClick.AddListener(action);
        return button;
    }

    private static float ColumnX(int column) => Gap + column * (CardWidth + Gap);

    // Foundations sit top left; the waste and stock top right, near the right thumb.
    private static Vector2 PileOrigin(int pile)
    {
        if (pile == Klondike.Stock) return new Vector2(ColumnX(6), 0);
        if (pile == Klondike.Waste) return new Vector2(ColumnX(5) - 2 * WasteStep, 0);
        if (pile < Klondike.FirstColumn) return new Vector2(ColumnX(pile - Klondike.FirstFoundation), 0);
        return new Vector2(ColumnX(pile - Klondike.FirstColumn), ColumnsTop);
    }

    // A card-shaped button. Press feedback is left out because it would undo a card's move.
    private static Image CardButton(Transform parent, string name, Color color)
    {
        var button = UiFactory.CreateButton(parent, name, "", ButtonRole.Control);
        Destroy(button.GetComponent<PressFeedback>());
        var image = button.GetComponent<Image>();
        image.color = color;
        UiFactory.Round(image, UiSprites.Rounded(), 18f);
        UiFactory.Place(image.rectTransform, 0, 0, CardWidth, CardHeight);
        return image;
    }

    private static Image Inner(Transform parent, string name, Color color, float inset, float radius)
    {
        var image = UiFactory.CreateImage(parent, name, color, radius);
        UiFactory.Place(image.rectTransform, inset, inset, CardWidth - 2 * inset, CardHeight - 2 * inset);
        return image;
    }

    private void BuildTable(RectTransform table)
    {
        for (int pile = 0; pile < Klondike.PileCount; pile++)
        {
            if (pile == Klondike.Waste) continue;
            int slotPile = pile;
            var slot = CardButton(table, "Pile" + pile, ArcadeTheme.Panel);
            var origin = PileOrigin(pile);
            slot.rectTransform.anchoredPosition = new Vector2(origin.x, -origin.y);
            slot.GetComponent<Button>().onClick.AddListener(() => _controller.Tap(slotPile, -1));
            if (pile == Klondike.Stock)
                UiFactory.Stretch(UiFactory.CreateText(slot.transform, "AGAIN", 36, ArcadeTheme.TextMuted).rectTransform);
            else if (pile < Klondike.FirstColumn)
                UiFactory.Stretch(UiFactory.CreateText(slot.transform, "A", 72, CardArt.Edge).rectTransform);
        }

        for (int id = 0; id < 52; id++)
        {
            int card = id;
            _cards[id] = CardButton(table, "Card" + id, CardArt.Edge);
            _cards[id].GetComponent<Button>().onClick.AddListener(() => TapCard(card));

            _faces[id] = Inner(_cards[id].transform, "Face", CardArt.Face, 4, 15f);
            var front = UiFactory.CreateRect(_cards[id].transform, "Front");
            UiFactory.Stretch(front);
            _fronts[id] = front.gameObject;
            // Rank and suit share the top strip, which is all that shows when cards overlap.
            var rank = UiFactory.CreateText(front, CardArt.RankName(id), 52, CardArt.SuitColor(id));
            UiFactory.Place(rank.rectTransform, 6, 2, 70, 60);
            CardArt.Icon(front, Klondike.Suit(id), CardArt.SuitColor(id), 90, 12, 40);
            CardArt.Icon(front, Klondike.Suit(id), CardArt.SuitColor(id), 31, 86, 80);

            _backs[id] = Inner(_cards[id].transform, "Back", CardArt.Back, 8, 12f).gameObject;
        }
    }

    private void TapCard(int card)
    {
        var game = _controller.Game;
        for (int pile = 0; pile < Klondike.PileCount; pile++)
            for (int i = 0; i < game.Pile(pile).Count; i++)
                if (game.Pile(pile)[i] == card)
                {
                    _controller.Tap(pile, i);
                    return;
                }
    }

    public void OnRestart()
    {
        _modal.Hide();
        _overAge = 0f;
        Refresh();
    }

    /// <summary>Puts every card where the game says it is.</summary>
    public void Refresh()
    {
        var game = _controller.Game;
        for (int pile = 0; pile < Klondike.PileCount; pile++)
        {
            var cards = game.Pile(pile);
            var position = PileOrigin(pile);
            for (int i = 0; i < cards.Count; i++)
            {
                int id = cards[i];
                bool up = game.IsFaceUp(pile, i);
                var at = position;
                // The waste fans out its last three; the newest is on the right and fully visible.
                if (pile == Klondike.Waste) at.x += Mathf.Max(0, i - Mathf.Max(0, cards.Count - 3)) * WasteStep;

                _cards[id].rectTransform.anchoredPosition = new Vector2(at.x, -at.y);
                _cards[id].transform.SetAsLastSibling();
                _fronts[id].SetActive(up);
                _backs[id].SetActive(!up);
                bool selected = pile == _controller.SelectedPile && i >= _controller.SelectedIndex;
                _faces[id].color = selected ? ArcadeTheme.Highlight : CardArt.Face;
                _cards[id].color = selected ? ArcadeTheme.Text : CardArt.Edge;

                if (pile >= Klondike.FirstColumn) position.y += up ? ShownStep : HiddenStep;
            }
        }
        _moves.text = game.Moves.ToString();
    }

    public void Render()
    {
        var game = _controller.Game;
        _won.text = _controller.BestScore.ToString();
        _undo.interactable = game.CanUndo && !_controller.IsFinishing;
        _finish.gameObject.SetActive(game.CanFinish && !_controller.IsFinishing);

        // Let the last card be seen before the results cover it.
        if (game.IsWon) _overAge += Time.unscaledDeltaTime;
        bool showResults = game.IsWon && _overAge >= ResultsDelay;
        if (!showResults && !_controller.IsPaused)
        {
            if (_modal.IsOpen) _modal.Hide();
            return;
        }
        if (_modal.IsOpen && _showingOver == showResults) return;

        _showingOver = showResults;
        string moves = game.Moves.ToString();
        if (showResults)
            _modal.Show("You win!", moves, "moves", "PLAY AGAIN", false, 0.6f);
        else
            _modal.Show("PAUSED", moves, "moves", "KEEP GOING", false, 0f);
    }
}
