using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the sky, balloon, birds, stars and clouds, the steering strip, and the pause and results screens.</summary>
public class BalloonView : MonoBehaviour
{
    private const float Unit = 100f;       // design units per cell
    private const float ViewHeight = 12f;  // cells of sky on screen
    private const float BalloonAbove = 3.5f; // cells of sky below the balloon
    private const float ResultsDelay = 0.8f;
    private const int CloudCount = 6;

    private class Droplet
    {
        public Image Image;
        public Vector2 Position, Velocity; // screen design units
        public float Age, Life;
    }

    private BalloonGameController _controller;
    private RectTransform _field, _layer;
    private Image _sky;
    private Text _height, _lives, _best, _cheer, _hint;
    private Image _cheerBacking;
    private SteerStrip _strip;
    private GameObject _stripObject;
    private ArcadeModal _modal;
    private BalloonWorld _builtFor;
    private RectTransform _balloon;
    private Image[] _balloonImages;
    private readonly List<RectTransform> _clouds = new List<RectTransform>();
    private readonly Dictionary<BalloonBird, RectTransform> _birds = new Dictionary<BalloonBird, RectTransform>();
    private readonly Dictionary<BalloonStar, RectTransform> _stars = new Dictionary<BalloonStar, RectTransform>();
    private readonly List<Droplet> _droplets = new List<Droplet>();
    private float _cheerAge = 10f;
    private float _overAge;
    private bool _showingOver;
    private float _lean;

    public float StripValue => _strip != null ? _strip.Value : 0f;

    public void Build(BalloonGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("BalloonCanvas");
        float width = BalloonWorld.Width * Unit, height = ViewHeight * Unit;
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        var field = UiFactory.CreateBand(root, "Field", 0.5f, height);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, 380);

        UiFactory.Place(UiFactory.CreateText(header, "Balloon Float", 72, ArcadeTheme.Text).rectTransform,
            0, 20, UiFactory.Width, 120);
        _height = UiFactory.CreateStatTile(header, "HEIGHT", 40, 160, 320, 160, 60);
        _lives = UiFactory.CreateStatTile(header, "LIVES", 380, 160, 320, 160, 60);
        _best = UiFactory.CreateStatTile(header, "BEST", 720, 160, 320, 160, 60);

        _sky = UiFactory.CreateImage(field, "Sky", BalloonArt.SkyAt(0f), 36f);
        _field = _sky.rectTransform;
        UiFactory.Place(_field, (UiFactory.Width - width) / 2f, 0, width, height);
        _layer = UiFactory.CreateRect(_field, "Layer");
        UiFactory.Stretch(_layer);
        _layer.gameObject.AddComponent<RectMask2D>(); // birds fly in from beyond the edges
        for (int i = 0; i < CloudCount; i++)
        {
            var cloud = BalloonArt.MakeCloud(_layer, 70f + (i % 3) * 25f);
            _clouds.Add(cloud);
        }

        // On its own backing, so the words stay readable over clouds and birds.
        _cheerBacking = UiFactory.CreateImage(_field, "CheerBacking", ArcadeTheme.Well);
        UiFactory.Place(_cheerBacking.rectTransform, (width - 800) / 2f, height * 0.3f, 800, 150);
        _cheer = UiFactory.CreateText(_cheerBacking.transform, "", 84, ArcadeTheme.Text);
        UiFactory.Stretch(_cheer.rectTransform);

        var strip = UiFactory.CreateImage(controls, "Strip", ArcadeTheme.Panel, 80f);
        strip.raycastTarget = true;
        UiFactory.Place(strip.rectTransform, 40, 20, 1000, 160);
        var knob = UiFactory.CreateImage(strip.transform, "Knob", ArcadeTheme.Control, 60f);
        knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        knob.rectTransform.sizeDelta = new Vector2(240, 120);
        knob.rectTransform.anchoredPosition = Vector2.zero;
        _strip = strip.gameObject.AddComponent<SteerStrip>();
        _strip.Knob = knob.rectTransform;
        _stripObject = strip.gameObject;
        _hint = UiFactory.CreateText(controls, "Tilt your phone to steer", 52, ArcadeTheme.Text);
        UiFactory.Place(_hint.rectTransform, 40, 50, 1000, 100);

        var pause = UiFactory.CreateButton(controls, "PauseButton", "PAUSE", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)pause.transform, 40, 210, 480, 140);
        pause.onClick.AddListener(() => _controller.SetPaused(true));
        var center = UiFactory.CreateButton(controls, "RecenterButton", "RECENTER", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)center.transform, 560, 210, 480, 140);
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
        if (BalloonGameController.HasSensor)
            _modal.AddToggle("TILT", () => _controller.UseTilt, value =>
            {
                _controller.UseTilt = value;
                _controller.Recenter();
            });
    }

    private static Vector2 Screen(float x, float screenCellsFromBottom, float height) =>
        new Vector2(x * Unit, -(height - screenCellsFromBottom * Unit));

    public void OnRestart()
    {
        _modal.Hide();
        _overAge = 0f;
        _lean = 0f;
        Cheer("Up we go!");
    }

    public void OnEvent(BalloonEvent e)
    {
        bool still = ArcadeFeedback.ReduceMotion;
        var world = _controller.World;
        var at = Screen(e.Position.x, e.Position.y - world.Height + BalloonAbove, ViewHeight * Unit);
        switch (e.Type)
        {
            case BalloonEventType.StarCollected:
                if (!still) Burst(at, 7, 260f, BalloonArt.Star);
                break;
            case BalloonEventType.Hit:
                if (!still) Burst(at, 8, 300f, Color.white);
                Cheer("Bonk! Keep floating");
                break;
            case BalloonEventType.Over:
                if (!still) Burst(at, 12, 340f, BalloonArt.BalloonPink);
                Cheer("Pop!");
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
                Image = UiFactory.CreateImage(_layer, "Spark", color, 20f),
                Position = position,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed * (0.5f + Random.value),
                Life = 0.45f + Random.value * 0.25f
            };
            BalloonArt.Anchor(droplet.Image.rectTransform);
            droplet.Image.rectTransform.sizeDelta = Vector2.one * (14f + Random.value * 16f);
            _droplets.Add(droplet);
        }
    }

    private void BuildBalloon()
    {
        _balloon = BalloonArt.MakeBalloon(_layer, Unit * 1.15f);
        _balloonImages = _balloon.GetComponentsInChildren<Image>();
    }

    public void Render()
    {
        var world = _controller.World;
        float height = ViewHeight * Unit;
        if (world != _builtFor)
        {
            _builtFor = world;
            foreach (var bird in _birds.Values) if (bird != null) Destroy(bird.gameObject);
            foreach (var star in _stars.Values) if (star != null) Destroy(star.gameObject);
            _birds.Clear();
            _stars.Clear();
            if (_balloon != null) Destroy(_balloon.gameObject);
            BuildBalloon();
        }
        bool tilt = _controller.UseTilt;
        _stripObject.SetActive(!tilt);
        _hint.gameObject.SetActive(tilt);

        _sky.color = BalloonArt.SkyAt(world.Height);
        bool still = ArcadeFeedback.ReduceMotion;

        // Clouds drift down slowly, which is what makes the balloon feel like it is rising.
        float span = height + 400f;
        for (int i = 0; i < _clouds.Count; i++)
        {
            float baseY = (i * 0.618f % 1f) * span;
            float y = Mathf.Repeat(baseY - world.Height * Unit * 0.5f, span) - 200f;
            float x = ((i * 0.37f + 0.1f) % 1f) * BalloonWorld.Width * Unit;
            _clouds[i].anchoredPosition = new Vector2(x, -y);
        }

        foreach (var bird in world.Birds) Place(_birds, bird, () => BalloonArt.MakeBird(_layer, Unit * 1.1f), bird.Position, world, height);
        foreach (var star in world.StarList) Place(_stars, star, () => BalloonArt.MakeStar(_layer, Unit * 0.9f), star.Position, world, height);
        Prune(_birds, world.Birds.Contains);
        Prune(_stars, world.StarList.Contains);

        foreach (var pair in _birds)
        {
            float flap = still ? 1f : 1f + Mathf.Sin(Time.time * 14f + pair.Key.Position.y) * 0.18f;
            pair.Value.localScale = new Vector3(pair.Key.Speed > 0 ? 1f : -1f, flap, 1f);
        }
        if (!still)
            foreach (var pair in _stars) pair.Value.localRotation = Quaternion.Euler(0, 0, Time.time * 40f);

        // The balloon leans into its turn and bobs a little.
        _lean = Mathf.Lerp(_lean, world.SideVelocity / BalloonWorld.MaxSideSpeed, 1f - Mathf.Exp(-8f * Time.deltaTime));
        float bob = still ? 0f : Mathf.Sin(Time.time * 3f) * 6f;
        var position = Screen(world.X, BalloonAbove, height);
        _balloon.anchoredPosition = position + new Vector2(0f, bob);
        _balloon.localRotation = Quaternion.Euler(0, 0, still ? 0f : -_lean * 14f);
        // Blink while safe after a bonk.
        bool blink = world.Safe > 0f && (int)(world.Safe * 10f) % 2 == 0;
        foreach (var image in _balloonImages)
        {
            var color = image.color;
            color.a = blink ? 0.35f : (image.name == "Shine" ? 0.55f : 1f);
            image.color = color;
        }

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
            d.Image.rectTransform.anchoredPosition = d.Position + d.Velocity * d.Age;
            d.Image.rectTransform.localScale = Vector3.one * (1f - t * 0.6f);
            var color = d.Image.color;
            color.a = 1f - t * t;
            d.Image.color = color;
        }

        _cheerAge += Time.deltaTime;
        _cheerBacking.gameObject.SetActive(_cheerAge < 1.4f);
        _cheerBacking.transform.localScale = Vector3.one * (still ? 1f
            : 1f + Mathf.Sin(Mathf.Clamp01(_cheerAge / 0.3f) * Mathf.PI) * 0.08f);
        _height.text = world.Score + "";
        _lives.text = Mathf.Max(0, world.Lives).ToString();
        _best.text = _controller.BestScore.ToString();

        RenderModal();
    }

    private void Place<T>(Dictionary<T, RectTransform> map, T key, System.Func<RectTransform> make,
        Vector2 position, BalloonWorld world, float height)
    {
        if (!map.TryGetValue(key, out var rect))
        {
            rect = make();
            map[key] = rect;
        }
        rect.anchoredPosition = Screen(position.x, position.y - world.Height + BalloonAbove, height);
    }

    private static void Prune<T>(Dictionary<T, RectTransform> map, System.Func<T, bool> alive)
    {
        List<T> gone = null;
        foreach (var key in map.Keys)
            if (!alive(key)) (gone ??= new List<T>()).Add(key);
        if (gone == null) return;
        foreach (var key in gone)
        {
            Destroy(map[key].gameObject);
            map.Remove(key);
        }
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
        var world = _controller.World;
        string detail = world.Metres + " m  +  " + world.Stars + " stars";
        if (showResults)
            _modal.Show("WHAT A FLIGHT!", world.Score.ToString(), detail, "PLAY AGAIN", _controller.IsNewBest, 0.8f);
        else
            _modal.Show("PAUSED", world.Score.ToString(), detail + "  -  Best " + _controller.BestScore, "KEEP GOING", false, 0f);
    }
}
