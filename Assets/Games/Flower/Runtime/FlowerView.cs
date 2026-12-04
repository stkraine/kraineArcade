using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the field, the dig/mark switch and the pause and results screens.</summary>
public class FlowerView : MonoBehaviour
{
    private const float MaxWidth = 1020f;
    private const float MaxHeight = 1220f;
    private const float Gap = 6f;
    private const float ResultsDelay = 1.3f;

    private static readonly Color Grass = new Color32(172, 214, 158, 255);
    private static readonly Color Soil = new Color32(243, 232, 212, 255);

    private static readonly Color[] NumberColors =
    {
        new Color32(70, 110, 190, 255), new Color32(60, 130, 80, 255), new Color32(185, 60, 90, 255),
        new Color32(120, 80, 170, 255), new Color32(160, 100, 30, 255)
    };

    private class Cell
    {
        public Image Face;
        public Text Number;
        public GameObject Flower, Marker;
    }

    private FlowerGameController _controller;
    private RectTransform _area, _field;
    private Cell[] _cells;
    private Text _flowers, _cleared, _size, _hint, _modeLabel;
    private Image _modeFace;
    private ArcadeModal _modal;
    private bool _showingOver;
    private float _overAge;

    public void Build(FlowerGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("FlowerCanvas");
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        _area = UiFactory.CreateBand(root, "Field", 0.5f, MaxHeight);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 320);

        UiFactory.Place(UiFactory.CreateText(header, "Flower Field", 72, ArcadeTheme.Text).rectTransform,
            30, 20, 720, 130);
        var pause = UiFactory.CreateButton(header, "PauseButton", "PAUSE", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)pause.transform, 810, 20, 240, 130);
        pause.onClick.AddListener(() => _controller.SetPaused(true));
        _size = UiFactory.CreateStatTile(header, "SIZE", 30, 170, 340, 150, 52);
        _flowers = UiFactory.CreateStatTile(header, "FLOWERS", 390, 170, 320, 150, 60);
        _cleared = UiFactory.CreateStatTile(header, "CLEARED", 730, 170, 320, 150, 60);

        _hint = UiFactory.CreateText(controls, "", ArcadeTheme.BodySize, ArcadeTheme.TextMuted, false);
        UiFactory.Place(_hint.rectTransform, 0, 50, UiFactory.Width, 70);
        var mode = UiFactory.CreateButton(controls, "ModeButton", " ", ButtonRole.Control, 52);
        UiFactory.Place((RectTransform)mode.transform, 240, 140, 600, 150);
        mode.onClick.AddListener(_controller.ToggleMarking);
        _modeFace = mode.GetComponent<Image>();
        _modeLabel = mode.GetComponentInChildren<Text>();

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.IsOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        _modal.AddChoice("SizeChoice", () => "SIZE: " + FlowerGameController.Sizes[_controller.SizeIndex].name,
            _controller.NextSize);
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
    }

    public void OnRestart()
    {
        _modal.Hide();
        _overAge = 0f;
        BuildField(_controller.Field);
    }

    private void BuildField(FlowerField field)
    {
        if (_field != null)
        {
            _field.gameObject.SetActive(false);
            Destroy(_field.gameObject);
        }

        float size = Mathf.Min((MaxWidth - (field.Columns - 1) * Gap) / field.Columns,
            (MaxHeight - (field.Rows - 1) * Gap) / field.Rows);
        float width = field.Columns * (size + Gap) - Gap, height = field.Rows * (size + Gap) - Gap;
        _field = UiFactory.CreateRect(_area, "Patch");
        UiFactory.Place(_field, (UiFactory.Width - width) / 2f, (MaxHeight - height) / 2f, width, height);

        _cells = new Cell[field.CellCount];
        for (int i = 0; i < field.CellCount; i++)
            _cells[i] = CreateCell(i, i % field.Columns * (size + Gap), i / field.Columns * (size + Gap), size);
    }

    private Cell CreateCell(int index, float x, float y, float size)
    {
        var button = UiFactory.CreateButton(_field, "Cell" + index, "", ButtonRole.Control);
        UiFactory.Place((RectTransform)button.transform, x, y, size, size);
        button.onClick.AddListener(() => _controller.Tap(index));
        var cell = new Cell { Face = button.GetComponent<Image>() };
        UiFactory.Round(cell.Face, UiSprites.Rounded(), size * 0.2f);

        cell.Number = UiFactory.CreateText(button.transform, "", Mathf.RoundToInt(size * 0.58f), ArcadeTheme.Text);
        UiFactory.Stretch(cell.Number.rectTransform);
        cell.Flower = CreateFlower(button.transform, size * 0.8f, ArcadeTheme.Primary).gameObject;
        cell.Marker = CreateMarker(button.transform, size).gameObject;
        return cell;
    }

    /// <summary>Five round petals around a yellow middle.</summary>
    public static RectTransform CreateFlower(Transform parent, float size, Color petals)
    {
        var flower = UiFactory.CreateRect(parent, "Flower");
        flower.sizeDelta = new Vector2(size, size);
        for (int i = 0; i < 5; i++)
        {
            float angle = (90f + i * 72f) * Mathf.Deg2Rad;
            Dot(flower, petals, size * 0.46f, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size * 0.27f);
        }
        Dot(flower, ArcadeTheme.Highlight, size * 0.34f, Vector2.zero);
        return flower;
    }

    private static void Dot(Transform parent, Color color, float size, Vector2 position)
    {
        var dot = UiFactory.CreateImage(parent, "Dot", color, size / 2f);
        dot.rectTransform.sizeDelta = new Vector2(size, size);
        dot.rectTransform.anchoredPosition = position;
    }

    // A little flag on a stick.
    private static RectTransform CreateMarker(Transform parent, float size)
    {
        var marker = UiFactory.CreateRect(parent, "Marker");
        marker.sizeDelta = new Vector2(size, size);
        Block(marker, ArcadeTheme.Text, size * 0.08f, size * 0.6f, -size * 0.12f, 0);
        Block(marker, new Color32(190, 60, 85, 255), size * 0.36f, size * 0.28f, size * 0.09f, size * 0.15f);
        return marker;
    }

    private static void Block(Transform parent, Color color, float width, float height, float x, float y)
    {
        var block = UiFactory.CreateImage(parent, "Block", color, Mathf.Min(width, height) * 0.3f);
        block.rectTransform.sizeDelta = new Vector2(width, height);
        block.rectTransform.anchoredPosition = new Vector2(x, y);
    }

    public void Render()
    {
        var field = _controller.Field;
        for (int i = 0; i < _cells.Length; i++)
        {
            var cell = _cells[i];
            bool open = field.IsOpen(i);
            // The flowers all bloom once the field is finished.
            bool bloom = field.IsOver && field.HasFlower(i);
            cell.Face.color = i == field.Trodden ? ArcadeTheme.Highlight : open || bloom ? Soil : Grass;
            int nearby = open ? field.Nearby(i) : 0;
            cell.Number.text = nearby > 0 ? nearby.ToString() : "";
            if (nearby > 0) cell.Number.color = NumberColors[Mathf.Min(nearby, NumberColors.Length) - 1];
            cell.Flower.SetActive(bloom);
            cell.Marker.SetActive(!open && !bloom && field.IsMarked(i));
        }

        _size.text = FlowerGameController.Sizes[_controller.SizeIndex].name;
        // Flowers left to find, going by the markers.
        _flowers.text = (field.Flowers - field.MarkCount).ToString();
        _cleared.text = _controller.BestScore.ToString();
        _modeLabel.text = _controller.Marking ? "MARKING" : "DIGGING";
        _modeFace.color = _controller.Marking ? ArcadeTheme.Primary : ArcadeTheme.Control;
        _hint.text = _controller.Marking ? "Tap where you think a flower is" : "Dig, but don't step on a flower";

        RenderModal(field);
    }

    private void RenderModal(FlowerField field)
    {
        // Let the flowers be seen before the results cover them.
        if (field.IsOver) _overAge += Time.unscaledDeltaTime;
        bool showResults = field.IsOver && _overAge >= ResultsDelay;

        if (!showResults && !_controller.IsPaused)
        {
            if (_modal.IsOpen) _modal.Hide();
            return;
        }
        if (_modal.IsOpen && _showingOver == showResults) return;

        _showingOver = showResults;
        string flowers = field.Flowers.ToString();
        if (showResults)
            _modal.Show(field.IsWon ? "You did it!" : "Oh, a flower!", flowers,
                field.IsWon ? "flowers kept safe" : "flowers in bloom", field.IsWon ? "PLAY AGAIN" : "TRY AGAIN",
                false, 0.6f);
        else
            _modal.Show("PAUSED", flowers, "flowers hidden", "KEEP GOING", false, 0f);
    }
}
