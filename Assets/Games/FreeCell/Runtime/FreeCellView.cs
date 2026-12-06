using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the table. Each of the 52 cards is one button that is moved from pile to pile.</summary>
public class FreeCellView : MonoBehaviour
{
    private const float CardWidth = 122f, CardHeight = 170f;
    private const float Gap = (UiFactory.Width - 8 * CardWidth) / 9f;
    private const float ColumnsTop = 214f;
    private const float ColumnStep = 50f;
    private const float ResultsDelay = 0.9f;

    private FreeCellGameController _controller;
    private readonly Image[] _cards = new Image[52];
    private readonly Image[] _faces = new Image[52];
    private Text _moves, _won;
    private Button _undo, _finish;
    private ArcadeModal _modal;
    private float _overAge;
    private bool _showingOver;

    public void Build(FreeCellGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("FreeCellCanvas");
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        var table = UiFactory.CreateRect(root, "Table");
        UiFactory.Place(table, 0, 360, UiFactory.Width, 1320);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 200);

        UiFactory.Place(UiFactory.CreateText(header, "FreeCell", 72, ArcadeTheme.Text).rectTransform,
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
        _modal.AddChoice("NewDeal", () => "NEW DEAL", () =>
        {
            _controller.Restart();
            _controller.SetPaused(true);
        });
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

    // Free cells top left, foundations top right, then the eight columns.
    private static Vector2 PileOrigin(int pile)
    {
        if (pile < FreeCellGame.FirstColumn) return new Vector2(ColumnX(pile), 0);
        return new Vector2(ColumnX(pile - FreeCellGame.FirstColumn), ColumnsTop);
    }

    // A card-shaped button. Press feedback is left out because it would undo a card's move.
    private static Image CardButton(Transform parent, string name, Color color)
    {
        var button = UiFactory.CreateButton(parent, name, "", ButtonRole.Control);
        Destroy(button.GetComponent<PressFeedback>());
        var image = button.GetComponent<Image>();
        image.color = color;
        UiFactory.Round(image, UiSprites.Rounded(), 16f);
        UiFactory.Place(image.rectTransform, 0, 0, CardWidth, CardHeight);
        return image;
    }

    private void BuildTable(RectTransform table)
    {
        for (int pile = 0; pile < FreeCellGame.PileCount; pile++)
        {
            int slotPile = pile;
            var slot = CardButton(table, "Pile" + pile, ArcadeTheme.Panel);
            var origin = PileOrigin(pile);
            slot.rectTransform.anchoredPosition = new Vector2(origin.x, -origin.y);
            slot.GetComponent<Button>().onClick.AddListener(() => _controller.Tap(slotPile, -1));
            if (pile >= FreeCellGame.FirstFoundation && pile < FreeCellGame.FirstColumn)
                UiFactory.Stretch(UiFactory.CreateText(slot.transform, "A", 64, FreeCellArt.Edge).rectTransform);
        }

        for (int id = 0; id < 52; id++)
        {
            int card = id;
            _cards[id] = CardButton(table, "Card" + id, FreeCellArt.Edge);
            _cards[id].GetComponent<Button>().onClick.AddListener(() => TapCard(card));

            var face = UiFactory.CreateImage(_cards[id].transform, "Face", FreeCellArt.Face, 13f);
            UiFactory.Place(face.rectTransform, 4, 4, CardWidth - 8, CardHeight - 8);
            _faces[id] = face;
            // Rank and suit share the top strip, which is all that shows when cards overlap.
            var rank = UiFactory.CreateText(_cards[id].transform, FreeCellArt.RankName(id), 44, FreeCellArt.SuitColor(id));
            UiFactory.Place(rank.rectTransform, 4, 2, 58, 46);
            FreeCellArt.Icon(_cards[id].transform, FreeCellGame.Suit(id), FreeCellArt.SuitColor(id), 66, 8, 36);
            FreeCellArt.Icon(_cards[id].transform, FreeCellGame.Suit(id), FreeCellArt.SuitColor(id), 31, 72, 60);
        }
    }

    private void TapCard(int card)
    {
        var game = _controller.Game;
        for (int pile = 0; pile < FreeCellGame.PileCount; pile++)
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
        for (int pile = 0; pile < FreeCellGame.PileCount; pile++)
        {
            var cards = game.Pile(pile);
            var position = PileOrigin(pile);
            for (int i = 0; i < cards.Count; i++)
            {
                int id = cards[i];
                _cards[id].rectTransform.anchoredPosition = new Vector2(position.x, -position.y);
                _cards[id].transform.SetAsLastSibling();
                bool selected = pile == _controller.SelectedPile && i >= _controller.SelectedIndex;
                _faces[id].color = selected ? ArcadeTheme.Highlight : FreeCellArt.Face;
                _cards[id].color = selected ? ArcadeTheme.Text : FreeCellArt.Edge;
                if (pile >= FreeCellGame.FirstColumn) position.y += ColumnStep;
            }
        }
        _moves.text = game.Moves.ToString();
    }

    public void Render()
    {
        var game = _controller.Game;
        _won.text = _controller.BestScore.ToString();
        _undo.interactable = game.CanUndo && !_controller.IsFinishing;
        _finish.gameObject.SetActive(!_controller.IsFinishing && game.CanFinish);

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
