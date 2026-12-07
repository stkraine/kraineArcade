using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the road, river, cars, logs and frog, the hop buttons, and the pause and results screens.</summary>
public class PondView : MonoBehaviour
{
    private const float Unit = 100f; // design units per cell
    private const float ResultsDelay = 0.6f;

    private class Droplet
    {
        public Image Image;
        public Vector2 Position, Velocity;
        public float Age, Life;
    }

    private PondGameController _controller;
    private RectTransform _field, _layer;
    private Text _level, _lives, _best, _cheer;
    private Image _cheerBacking;
    private ArcadeModal _modal;
    private PondWorld _builtFor;
    private RectTransform _frog;
    private Image _frogBody;
    private Vector2 _frogShown;
    private bool _frogSnap = true;
    private readonly List<List<RectTransform>> _items = new List<List<RectTransform>>();
    private readonly List<Droplet> _droplets = new List<Droplet>();
    private float _cheerAge = 10f;
    private float _overAge;
    private bool _showingOver;

    public void Build(PondGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("PondCanvas");
        float width = PondWorld.Cols * Unit, height = PondWorld.Rows * Unit;
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        var field = UiFactory.CreateBand(root, "Field", 0.5f, height);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 380);

        UiFactory.Place(UiFactory.CreateText(header, "Pond Hop", 72, ArcadeTheme.Text).rectTransform,
            0, 20, UiFactory.Width, 120);
        _level = UiFactory.CreateStatTile(header, "LEVEL", 40, 160, 320, 160, 60);
        _lives = UiFactory.CreateStatTile(header, "LIVES", 380, 160, 320, 160, 60);
        _best = UiFactory.CreateStatTile(header, "BEST", 720, 160, 320, 160, 60);

        var board = UiFactory.CreateImage(field, "Board", PondArt.Grass, 36f);
        _field = board.rectTransform;
        UiFactory.Place(_field, (UiFactory.Width - width) / 2f, 0, width, height);
        BuildRows();
        _layer = UiFactory.CreateRect(_field, "Layer");
        UiFactory.Stretch(_layer);
        _layer.gameObject.AddComponent<RectMask2D>(); // cars and logs slide in from beyond the edges

        // On its own backing, so the words stay readable over the traffic.
        _cheerBacking = UiFactory.CreateImage(_field, "CheerBacking", ArcadeTheme.Well);
        UiFactory.Place(_cheerBacking.rectTransform, (width - 800) / 2f, height * 0.44f, 800, 150);
        _cheer = UiFactory.CreateText(_cheerBacking.transform, "", 84, ArcadeTheme.Text);
        UiFactory.Stretch(_cheer.rectTransform);

        var pause = UiFactory.CreateButton(controls, "PauseButton", "PAUSE", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)pause.transform, 40, 20, 280, 150);
        pause.onClick.AddListener(() => _controller.SetPaused(true));
        HopButton(controls, "UpButton", "UP", ButtonRole.Primary, 350, 20, 690, 0, -1);
        HopButton(controls, "LeftButton", "LEFT", ButtonRole.Secondary, 40, 195, 320, -1, 0);
        HopButton(controls, "DownButton", "DOWN", ButtonRole.Secondary, 380, 195, 320, 0, 1);
        HopButton(controls, "RightButton", "RIGHT", ButtonRole.Secondary, 720, 195, 320, 1, 0);

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.IsOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
    }

    // Hops react as soon as a finger touches the button.
    private void HopButton(Transform parent, string name, string label, ButtonRole role, float x, float y, float w, int dx, int dy)
    {
        var button = UiFactory.CreateButton(parent, name, label, role, 50);
        UiFactory.Place((RectTransform)button.transform, x, y, w, 150);
        button.gameObject.AddComponent<TouchDown>().Pressed = () => _controller.Hop(dx, dy);
    }

    private void BuildRows()
    {
        for (int row = 0; row < PondWorld.Rows; row++)
        {
            var terrain = PondWorld.TerrainOf(row);
            var color = terrain == PondTerrain.Road ? PondArt.Road
                : terrain == PondTerrain.Water ? PondArt.Water
                : (row == PondWorld.GoalRow ? PondArt.GrassAlt : PondArt.Grass);
            var strip = UiFactory.CreateImage(_field, "Row", color, 0f);
            UiFactory.Place(strip.rectTransform, 0, row * Unit, PondWorld.Cols * Unit, Unit);
            if (terrain == PondTerrain.Road && row > 6 && row < 10 + 0)
                Dashes(row, PondArt.RoadLine);
            if (terrain == PondTerrain.Water)
                Dashes(row, PondArt.Ripple);
        }
        // Lily pads along the far bank are the goal.
        for (int i = 0; i < PondWorld.Cols; i += 2)
        {
            var pad = UiFactory.CreateImage(_field, "Pad", new Color32(120, 200, 130, 255), 30f);
            UiFactory.Place(pad.rectTransform, i * Unit + 20, 20, Unit - 40, Unit - 40);
        }
    }

    private void Dashes(int row, Color color)
    {
        for (int i = 0; i < PondWorld.Cols; i += 2)
        {
            var dash = UiFactory.CreateImage(_field, "Dash", color, 4f);
            UiFactory.Place(dash.rectTransform, i * Unit + 25, row * Unit - 4, 50, 8);
        }
    }

    private static Vector2 At(float x, float y) => new Vector2(x * Unit, -y * Unit);

    public void OnRestart()
    {
        _modal.Hide();
        _overAge = 0f;
    }

    public void OnLevel()
    {
        _cheer.text = "Level " + _controller.Level;
        _cheerAge = 0f;
        _frogSnap = true;
    }

    public void OnRespawn() => _frogSnap = true;

    public void OnEvent(PondEvent e)
    {
        bool still = ArcadeFeedback.ReduceMotion;
        switch (e.Type)
        {
            case PondEventType.Crashed:
                ArcadeFeedback.Play(UiCue.GameOver);
                if (!still) Burst(e.Position, 8, 1.2f, new Color32(246, 210, 108, 255));
                Cheer(_controller.Lives <= 1 ? "Oops!" : "Oops! Try again");
                break;
            case PondEventType.Splashed:
                ArcadeFeedback.Play(UiCue.GameOver);
                if (!still) Burst(e.Position, 12, 1.5f, PondArt.Splash);
                Cheer(_controller.Lives <= 1 ? "Splash!" : "Splash! Try again");
                break;
            case PondEventType.Reached:
                Cheer("Made it!");
                break;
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
                Image = UiFactory.CreateImage(_layer, "Droplet", color, 20f),
                Position = position,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed * (0.5f + Random.value),
                Life = 0.45f + Random.value * 0.25f
            };
            PondArt.Anchor(droplet.Image.rectTransform);
            droplet.Image.rectTransform.sizeDelta = Vector2.one * (14f + Random.value * 16f);
            _droplets.Add(droplet);
        }
    }

    private void BuildLevel(PondWorld world)
    {
        _builtFor = world;
        foreach (Transform child in _layer) Destroy(child.gameObject);
        _items.Clear();
        foreach (var d in _droplets) if (d.Image != null) Destroy(d.Image.gameObject);
        _droplets.Clear();
        int colour = world.Level;
        foreach (var lane in world.Lanes)
        {
            var list = new List<RectTransform>();
            for (int i = 0; i < lane.Items.Count; i++)
            {
                list.Add(lane.Terrain == PondTerrain.Road
                    ? PondArt.MakeCar(_layer, lane.Length, Unit, colour + lane.Row + i, lane.Speed > 0)
                    : PondArt.MakeLog(_layer, lane.Length, Unit));
            }
            _items.Add(list);
        }
        _frog = PondArt.MakeFrog(_layer, Unit * 0.95f);
        _frogBody = _frog.Find("Body").GetComponent<Image>();
        _frogSnap = true;
    }

    public void Render()
    {
        var world = _controller.World;
        if (world != _builtFor) BuildLevel(world);

        for (int l = 0; l < world.Lanes.Count; l++)
        {
            var lane = world.Lanes[l];
            for (int i = 0; i < lane.Items.Count && i < _items[l].Count; i++)
                _items[l][i].anchoredPosition = At(lane.Items[i] + lane.Length / 2f, lane.Row + 0.5f);
        }

        // The frog glides to where it is; a hop is quick but not a teleport.
        var target = new Vector2(world.FrogX + 0.5f, world.FrogRow + 0.5f);
        if (_frogSnap || ArcadeFeedback.ReduceMotion) _frogShown = target;
        else _frogShown = Vector2.Lerp(_frogShown, target, 1f - Mathf.Exp(-28f * Time.deltaTime));
        _frogSnap = false;
        _frog.gameObject.SetActive(world.FrogAlive || _controller.Phase == PondPhase.Crossed);
        _frog.anchoredPosition = At(_frogShown.x, _frogShown.y);
        float stretch = ArcadeFeedback.ReduceMotion ? 0f : Mathf.Min(0.25f, (target - _frogShown).magnitude * 0.3f);
        _frog.localScale = new Vector3(1f - stretch * 0.4f, 1f + stretch, 1f);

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
            d.Image.rectTransform.anchoredPosition = At(d.Position.x + d.Velocity.x * d.Age, d.Position.y + d.Velocity.y * d.Age);
            d.Image.rectTransform.localScale = Vector3.one * (1f - t * 0.6f);
            var color = d.Image.color;
            color.a = 1f - t * t;
            d.Image.color = color;
        }

        _cheerAge += Time.deltaTime;
        _cheerBacking.gameObject.SetActive(_cheerAge < 1.4f);
        _cheerBacking.transform.localScale = Vector3.one * (ArcadeFeedback.ReduceMotion ? 1f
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
        string crossings = _controller.Crossings.ToString();
        if (showResults)
            _modal.Show("NICE HOPPING!", crossings, "crossings", "PLAY AGAIN", _controller.IsNewBest, 0.8f);
        else
            _modal.Show("PAUSED", crossings, "crossings  -  Best " + _controller.BestScore, "KEEP GOING", false, 0f);
    }
}
