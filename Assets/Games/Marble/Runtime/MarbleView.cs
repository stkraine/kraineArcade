using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the board, marble, holes and goal, the tilt pad, and the pause and results screens.</summary>
public class MarbleView : MonoBehaviour
{
    private const float Unit = 100f; // design units per cell
    private const float ResultsDelay = 0.8f;

    private class Droplet
    {
        public Image Image;
        public Vector2 Position, Velocity;
        public float Age, Life;
    }

    private MarbleGameController _controller;
    private RectTransform _field, _layer, _marble, _spin;
    private Text _level, _lives, _best, _cheer, _hint;
    private Image _cheerBacking;
    private TiltPad _pad;
    private GameObject _padObject;
    private ArcadeModal _modal;
    private MarbleWorld _builtFor;
    private readonly List<Droplet> _droplets = new List<Droplet>();
    private float _cheerAge = 10f;
    private float _overAge;
    private bool _showingOver;
    private float _fallAge;
    private float _roll;
    private Vector2 _lastPosition;

    public Vector2 PadValue => _pad != null ? _pad.Value : Vector2.zero;

    public void Build(MarbleGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("MarbleCanvas");
        float width = MarbleWorld.Cols * Unit, height = MarbleWorld.Rows * Unit;
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        var field = UiFactory.CreateBand(root, "Field", 0.5f, height);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 380);

        UiFactory.Place(UiFactory.CreateText(header, "Marble Maze", 72, ArcadeTheme.Text).rectTransform,
            0, 20, UiFactory.Width, 120);
        _level = UiFactory.CreateStatTile(header, "LEVEL", 40, 160, 320, 160, 60);
        _lives = UiFactory.CreateStatTile(header, "LIVES", 380, 160, 320, 160, 60);
        _best = UiFactory.CreateStatTile(header, "BEST", 720, 160, 320, 160, 60);

        var board = UiFactory.CreateImage(field, "Board", MarbleArt.Floor, 36f);
        _field = board.rectTransform;
        UiFactory.Place(_field, (UiFactory.Width - width) / 2f, 0, width, height);
        _layer = UiFactory.CreateRect(_field, "Layer");
        UiFactory.Stretch(_layer);

        // On its own backing, so the words stay readable over the maze.
        _cheerBacking = UiFactory.CreateImage(_field, "CheerBacking", ArcadeTheme.Well);
        UiFactory.Place(_cheerBacking.rectTransform, (width - 800) / 2f, height * 0.44f, 800, 150);
        _cheer = UiFactory.CreateText(_cheerBacking.transform, "", 84, ArcadeTheme.Text);
        UiFactory.Stretch(_cheer.rectTransform);

        var pad = UiFactory.CreateImage(controls, "Pad", ArcadeTheme.Panel, 170f);
        pad.raycastTarget = true;
        UiFactory.Place(pad.rectTransform, 50, 30, 340, 340);
        var knob = UiFactory.CreateImage(pad.transform, "Knob", ArcadeTheme.Control, 70f);
        knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        knob.rectTransform.sizeDelta = new Vector2(150, 150);
        knob.rectTransform.anchoredPosition = Vector2.zero;
        _pad = pad.gameObject.AddComponent<TiltPad>();
        _pad.Knob = knob.rectTransform;
        _padObject = pad.gameObject;
        _hint = UiFactory.CreateText(controls, "Tilt your phone to roll the marble", 40, ArcadeTheme.Text);
        UiFactory.Place(_hint.rectTransform, 40, 20, 340, 340);

        var pause = UiFactory.CreateButton(controls, "PauseButton", "PAUSE", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)pause.transform, 470, 40, 560, 150);
        pause.onClick.AddListener(() => _controller.SetPaused(true));
        var center = UiFactory.CreateButton(controls, "RecenterButton", "RECENTER", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)center.transform, 470, 220, 560, 130);
        center.onClick.AddListener(() =>
        {
            _controller.Recenter();
            Cheer("Recentered");
        });

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.IsOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
        if (MarbleGameController.HasSensor)
            _modal.AddToggle("TILT", () => _controller.UseTilt, value =>
            {
                _controller.UseTilt = value;
                _controller.Recenter();
            });
    }

    private static Vector2 At(Vector2 position) => new Vector2(position.x * Unit, -position.y * Unit);

    public void OnRestart()
    {
        _modal.Hide();
        _overAge = 0f;
    }

    public void OnLevel()
    {
        Cheer("Level " + _controller.Level);
        _fallAge = 0f;
    }

    public void OnRespawn() => _fallAge = 0f;

    public void OnEvent(MarbleEvent e)
    {
        bool still = ArcadeFeedback.ReduceMotion;
        if (e.Type == MarbleEventType.Fell)
        {
            _fallAge = 0f;
            if (!still) Burst(e.Position, 6, 1.0f, MarbleArt.HoleRim);
            Cheer(_controller.Lives <= 1 ? "Plop!" : "Plop! Try again");
        }
        else
        {
            if (!still) Burst(e.Position, 10, 1.4f, MarbleArt.Goal);
            Cheer("Made it!");
        }
    }

    private void Cheer(string text)
    {
        _cheer.text = text;
        _cheerAge = 0f;
    }

    private void Burst(Vector2 position, int count, float speed, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = Random.value * Mathf.PI * 2f;
            var droplet = new Droplet
            {
                Image = UiFactory.CreateImage(_layer, "Spark", color, 20f),
                Position = position,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed * (0.5f + Random.value),
                Life = 0.45f + Random.value * 0.25f
            };
            MarbleArt.Anchor(droplet.Image.rectTransform);
            droplet.Image.rectTransform.sizeDelta = Vector2.one * (14f + Random.value * 16f);
            _droplets.Add(droplet);
        }
    }

    private void BuildLevel(MarbleWorld world)
    {
        _builtFor = world;
        foreach (Transform child in _layer) Destroy(child.gameObject);
        _droplets.Clear();

        for (int x = 0; x < MarbleWorld.Cols; x++)
            for (int y = 0; y < MarbleWorld.Rows; y++)
            {
                char tile = world.TileAt(x, y);
                if (tile == '#')
                {
                    var shadow = UiFactory.CreateImage(_layer, "WallShadow", ArcadeTheme.Shadow, 22f);
                    UiFactory.Place(shadow.rectTransform, x * Unit + 2, y * Unit + 10, Unit - 4, Unit - 4);
                    var block = UiFactory.CreateImage(_layer, "Wall", MarbleArt.Wall, 22f);
                    UiFactory.Place(block.rectTransform, x * Unit + 2, y * Unit + 2, Unit - 4, Unit - 8);
                }
                else if ((x + y) % 2 == 1)
                {
                    var tint = UiFactory.CreateImage(_layer, "Tile", MarbleArt.FloorAlt, 0f);
                    UiFactory.Place(tint.rectTransform, x * Unit, y * Unit, Unit, Unit);
                }
                if (tile == 'o')
                {
                    var rim = UiFactory.CreateImage(_layer, "HoleRim", MarbleArt.HoleRim, 100f);
                    UiFactory.Place(rim.rectTransform, x * Unit + 8, y * Unit + 8, Unit - 16, Unit - 16);
                    var hole = UiFactory.CreateImage(rim.transform, "Hole", MarbleArt.Hole, 100f);
                    UiFactory.Place(hole.rectTransform, 8, 8, Unit - 32, Unit - 32);
                }
                else if (tile == 'G')
                {
                    var ring = UiFactory.CreateImage(_layer, "GoalRing", MarbleArt.Goal, 100f);
                    UiFactory.Place(ring.rectTransform, x * Unit + 8, y * Unit + 8, Unit - 16, Unit - 16);
                    var inner = UiFactory.CreateImage(ring.transform, "GoalInner", Color.white, 100f);
                    UiFactory.Place(inner.rectTransform, 18, 18, Unit - 52, Unit - 52);
                }
                else if (tile == 'S')
                {
                    var pad = UiFactory.CreateImage(_layer, "StartPad", new Color32(249, 184, 196, 255), 100f);
                    UiFactory.Place(pad.rectTransform, x * Unit + 14, y * Unit + 14, Unit - 28, Unit - 28);
                }
            }

        _marble = MarbleArt.MakeMarble(_layer, MarbleWorld.Radius * 2f * Unit * 1.12f, out _spin);
        _lastPosition = world.Position;
        _roll = 0f;
        _fallAge = 0f;
    }

    public void Render()
    {
        var world = _controller.World;
        if (world != _builtFor) BuildLevel(world);
        bool tilt = _controller.UseTilt;
        _padObject.SetActive(!tilt);
        _hint.gameObject.SetActive(tilt);
        bool still = ArcadeFeedback.ReduceMotion;

        // The marble shrinks into a hole it fell into.
        if (world.State == MarbleState.Fell)
        {
            _fallAge += Time.deltaTime;
            float t = Mathf.Clamp01(_fallAge / 0.35f);
            var position = Vector2.Lerp(world.Position, world.FellInto, t);
            _marble.anchoredPosition = At(position);
            _marble.localScale = Vector3.one * (still ? 0f : 1f - t);
            if (still) _marble.gameObject.SetActive(false);
        }
        else
        {
            _marble.gameObject.SetActive(true);
            _marble.anchoredPosition = At(world.Position);
            _marble.localScale = Vector3.one;
            // The pattern turns as the marble rolls, so it looks round.
            _roll += (world.Position - _lastPosition).magnitude * 3.2f;
            _lastPosition = world.Position;
            if (!still) _spin.localRotation = Quaternion.Euler(0f, 0f, -_roll * Mathf.Rad2Deg);
        }
        if (world.State != MarbleState.Fell) _lastPosition = world.Position;

        for (int i = _droplets.Count - 1; i >= 0; i--)
        {
            var d = _droplets[i];
            d.Age += Time.deltaTime;
            if (d.Age >= d.Life)
            {
                Destroy(d.Image.gameObject);
                _droplets.RemoveAt(i);
                continue;
            }
            float t = d.Age / d.Life;
            d.Image.rectTransform.anchoredPosition = At(d.Position + d.Velocity * d.Age);
            d.Image.rectTransform.localScale = Vector3.one * (1f - t * 0.6f);
            var color = d.Image.color;
            color.a = 1f - t * t;
            d.Image.color = color;
        }

        _cheerAge += Time.deltaTime;
        _cheerBacking.gameObject.SetActive(_cheerAge < 1.4f);
        _cheerBacking.transform.localScale = Vector3.one * (still ? 1f
            : 1f + Mathf.Sin(Mathf.Clamp01(_cheerAge / 0.3f) * Mathf.PI) * 0.08f);
        _level.text = _controller.Level.ToString();
        _lives.text = Mathf.Max(0, _controller.Lives).ToString();
        _best.text = _controller.BestScore.ToString();

        RenderModal();
    }

    private void RenderModal()
    {
        if (_controller.IsOver) _overAge += Time.unscaledDeltaTime;
        bool showResults = _controller.IsOver && _overAge >= ResultsDelay;
        if (!showResults && !_controller.IsPaused)
        {
            if (_modal.IsOpen) _modal.Hide();
            return;
        }
        if (_modal.IsOpen && _showingOver == showResults) return;

        _showingOver = showResults;
        string cleared = _controller.Cleared.ToString();
        if (showResults)
            _modal.Show("GOOD ROLLING!", cleared, "levels cleared", "PLAY AGAIN", _controller.IsNewBest, 0.8f);
        else
            _modal.Show("PAUSED", cleared, "levels cleared  -  Best " + _controller.BestScore, "KEEP GOING", false, 0f);
    }
}
