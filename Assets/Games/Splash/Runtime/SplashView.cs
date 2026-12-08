using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the field, carts and balloons, splashes, the thumb pad and the pause and results screens.</summary>
public class SplashView : MonoBehaviour
{
    private const float Unit = 90f; // design units per field unit
    private const float SoakTime = 0.7f;
    private const float ResultsDelay = 0.6f;
    private const float ControlsHeight = 500f;

    private class Droplet
    {
        public Image Image;
        public Vector2 Position, Velocity;
        public float Age, Life, Size;
    }

    private SplashGameController _controller;
    private RectTransform _field, _layer;
    private StickPad _stick;
    private Text _stage, _hearts, _best, _cheer;
    private Image _cheerBacking;
    private ArcadeModal _modal;
    private SplashWorld _builtFor;
    private SplashArt.Cart _playerCart;
    private readonly List<SplashArt.Cart> _enemyCarts = new List<SplashArt.Cart>();
    private readonly List<float> _enemyAges = new List<float>();
    private float _playerAge;
    private readonly List<Image> _shots = new List<Image>();
    private readonly List<Droplet> _droplets = new List<Droplet>();
    private float _cheerAge = 10f;
    private float _overAge;
    private bool _showingOver;

    public Vector2 StickValue => _stick != null ? _stick.Value : Vector2.zero;

    public void Build(SplashGameController controller)
    {
        _controller = controller;
        var root = UiFactory.CreateScreen("SplashCanvas");
        float width = SplashWorld.Width * Unit, height = SplashWorld.Height * Unit;
        var header = UiFactory.CreateBand(root, "Header", 0f, 340);
        var controls = UiFactory.CreateBand(root, "Controls", 1f, ControlsHeight);

        UiFactory.Place(UiFactory.CreateText(header, "Splash Carts", 72, ArcadeTheme.Text).rectTransform,
            0, 20, UiFactory.Width, 120);
        _stage = UiFactory.CreateStatTile(header, "STAGE", 40, 160, 320, 160, 60);
        _hearts = UiFactory.CreateStatTile(header, "HEARTS", 380, 160, 320, 160, 60);
        _best = UiFactory.CreateStatTile(header, "BEST", 720, 160, 320, 160, 60);

        // The field sits right under the header, which leaves the thumbs plenty of room at the bottom.
        var floor = UiFactory.CreateImage(root, "Floor", SplashArt.Floor, 36f);
        floor.raycastTarget = true;
        _field = floor.rectTransform;
        UiFactory.Place(_field, (UiFactory.Width - width) / 2f, 340, width, height);
        floor.gameObject.AddComponent<ArenaTap>().Tapped += _controller.Throw;
        for (int x = 0; x < SplashWorld.Width; x++)
            for (int y = 0; y < SplashWorld.Height; y++)
                if ((x + y) % 2 == 1)
                {
                    var tile = UiFactory.CreateImage(_field, "Tile", SplashArt.FloorAlt, 0f);
                    UiFactory.Place(tile.rectTransform, x * Unit, y * Unit, Unit, Unit);
                }
        _layer = UiFactory.CreateRect(_field, "Layer");
        UiFactory.Stretch(_layer);

        // On its own backing, so the words stay readable over walls and carts.
        _cheerBacking = UiFactory.CreateImage(_field, "CheerBacking", ArcadeTheme.Well);
        UiFactory.Place(_cheerBacking.rectTransform, (width - 800) / 2f, height * 0.44f, 800, 150);
        _cheer = UiFactory.CreateText(_cheerBacking.transform, "", 84, ArcadeTheme.Text);
        UiFactory.Stretch(_cheer.rectTransform);

        // A big pad, in from the corner so a thumb can reach all round it.
        var pad = UiFactory.CreateImage(controls, "Stick", ArcadeTheme.Panel, 235f);
        pad.raycastTarget = true;
        UiFactory.Place(pad.rectTransform, 90, 10, 470, 470);
        var knob = UiFactory.CreateImage(pad.transform, "Knob", ArcadeTheme.Control, 100f);
        knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        knob.rectTransform.sizeDelta = new Vector2(200, 200);
        knob.rectTransform.anchoredPosition = Vector2.zero;
        _stick = pad.gameObject.AddComponent<StickPad>();
        _stick.Knob = knob.rectTransform;

        var fire = UiFactory.CreateButton(controls, "FireButton", "THROW", ButtonRole.Primary, 52);
        UiFactory.Place((RectTransform)fire.transform, 640, 40, 400, 270);
        fire.gameObject.AddComponent<TouchDown>().Pressed = _controller.Fire;
        var pause = UiFactory.CreateButton(controls, "PauseButton", "PAUSE", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)pause.transform, 640, 340, 400, 120);
        pause.onClick.AddListener(() => _controller.SetPaused(true));

        _modal = ArcadeModal.Create(root, () =>
        {
            if (_controller.IsOver) _controller.Restart();
            else _controller.SetPaused(false);
        }, _controller.QuitToMenu);
        _modal.AddToggle("CALM", () => ArcadeFeedback.ReduceMotion, value => ArcadeFeedback.ReduceMotion = value);
    }

    // Field units (y down) to a position on the field.
    private static Vector2 At(Vector2 position) => new Vector2(position.x * Unit, -position.y * Unit);

    private static void Anchor(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    public void OnRestart()
    {
        _modal.Hide();
        _overAge = 0f;
    }

    /// <summary>A new stage has started: rebuild the walls and carts.</summary>
    public void OnStage()
    {
        _cheer.text = "Stage " + _controller.Stage;
        _cheerAge = 0f;
    }

    private void BuildStage(SplashWorld world)
    {
        _builtFor = world;
        foreach (Transform child in _layer) Destroy(child.gameObject);
        _shots.Clear();
        _enemyCarts.Clear();
        _enemyAges.Clear();
        _playerAge = 0f;
        foreach (var d in _droplets) if (d.Image != null) Destroy(d.Image.gameObject);
        _droplets.Clear();

        for (int x = 0; x < SplashWorld.Width; x++)
            for (int y = 0; y < SplashWorld.Height; y++)
                if (world.IsWall(x, y))
                {
                    var shadow = UiFactory.CreateImage(_layer, "WallShadow", ArcadeTheme.Shadow, 22f);
                    UiFactory.Place(shadow.rectTransform, x * Unit + 4, y * Unit + 10, Unit - 8, Unit - 8);
                    var block = UiFactory.CreateImage(_layer, "Wall", SplashArt.Block, 22f);
                    UiFactory.Place(block.rectTransform, x * Unit + 4, y * Unit + 2, Unit - 8, Unit - 8);
                }

        foreach (var enemy in world.Enemies) _enemyCarts.Add(NewCart(enemy.Kind));
        foreach (var _ in world.Enemies) _enemyAges.Add(0f);
        _playerCart = NewCart(0);
    }

    private SplashArt.Cart NewCart(int kind)
    {
        var cart = SplashArt.MakeCart(_layer, kind, Unit * 1.05f);
        Anchor(cart.Root);
        return cart;
    }

    public void OnEvent(SplashEvent e)
    {
        bool still = ArcadeFeedback.ReduceMotion;
        switch (e.Type)
        {
            case SplashEventType.Thrown: ArcadeFeedback.Play(UiCue.Press); break;
            case SplashEventType.Popped: if (!still) Burst(e.Position, 4, 0.5f, Color.white); break;
            case SplashEventType.Soaked:
                ArcadeFeedback.Play(UiCue.LineClear);
                if (!still) Burst(e.Position, 10, 1.4f, SplashArt.Droplet);
                break;
            case SplashEventType.PlayerHit:
                ArcadeFeedback.Play(UiCue.GameOver);
                if (!still) Burst(e.Position, 12, 1.4f, ArcadeTheme.Primary);
                _cheer.text = _controller.Hearts <= 1 ? "Splash!" : "Splash! Try again";
                _cheerAge = 0f;
                break;
            case SplashEventType.Cleared:
                _cheer.text = "Stage cleared!";
                _cheerAge = 0f;
                break;
        }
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
                Life = 0.45f + Random.value * 0.25f,
                Size = 14f + Random.value * 16f
            };
            Anchor(droplet.Image.rectTransform);
            droplet.Image.rectTransform.sizeDelta = Vector2.one * droplet.Size;
            _droplets.Add(droplet);
        }
    }

    public void Render()
    {
        var world = _controller.World;
        if (world != _builtFor) BuildStage(world);

        PlaceCart(_playerCart, world.Player, ref _playerAge, !world.PlayerWasHit);
        for (int i = 0; i < world.Enemies.Count; i++)
        {
            var age = _enemyAges[i];
            PlaceCart(_enemyCarts[i], world.Enemies[i], ref age, world.Enemies[i].Alive);
            _enemyAges[i] = age;
        }

        while (_shots.Count < world.Shots.Count)
        {
            var balloon = UiFactory.CreateImage(_layer, "Balloon", SplashArt.Balloon, 20f);
            Anchor(balloon.rectTransform);
            balloon.rectTransform.sizeDelta = Vector2.one * SplashWorld.ShotRadius * 2f * Unit * 1.5f;
            _shots.Add(balloon);
        }
        for (int i = 0; i < _shots.Count; i++)
        {
            bool used = i < world.Shots.Count;
            _shots[i].gameObject.SetActive(used);
            if (!used) continue;
            _shots[i].color = world.Shots[i].FromPlayer ? SplashArt.Balloon : ArcadeTheme.Primary;
            _shots[i].rectTransform.anchoredPosition = At(world.Shots[i].Position);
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
            d.Image.rectTransform.anchoredPosition = At(d.Position + d.Velocity * d.Age);
            d.Image.rectTransform.localScale = Vector3.one * (1f - t * 0.6f);
            var color = d.Image.color;
            color.a = 1f - t * t;
            d.Image.color = color;
        }

        _cheerAge += Time.deltaTime;
        _cheerBacking.gameObject.SetActive(_cheerAge < 1.4f);
        _cheerBacking.transform.localScale = Vector3.one * (ArcadeFeedback.ReduceMotion ? 1f
            : 1f + Mathf.Sin(Mathf.Clamp01(_cheerAge / 0.3f) * Mathf.PI) * 0.08f);
        _stage.text = _controller.Stage.ToString();
        _hearts.text = Mathf.Max(0, _controller.Hearts).ToString();
        _best.text = _controller.BestScore.ToString();

        RenderModal();
    }

    // A soaked cart shrinks and turns to a bubble; a cart that is still in play wobbles slightly.
    private void PlaceCart(SplashArt.Cart cart, SplashActor actor, ref float soakedAge, bool inPlay)
    {
        if (inPlay) soakedAge = 0f;
        else soakedAge += Time.deltaTime;
        bool gone = soakedAge >= SoakTime;
        cart.Root.gameObject.SetActive(!gone);
        if (gone) return;

        float t = soakedAge / SoakTime;
        bool still = ArcadeFeedback.ReduceMotion;
        cart.Root.anchoredPosition = At(actor.Position) + (inPlay || still ? Vector2.zero : new Vector2(0f, t * 40f));
        cart.Root.localScale = Vector3.one * (inPlay || still ? 1f : 1f - t * 0.6f);
        cart.Turret.localRotation = Quaternion.Euler(0f, 0f, -actor.AimAngle);
        cart.Body.color = inPlay ? SplashArt.CartColor(actor.Kind)
            : Color.Lerp(SplashArt.CartColor(actor.Kind), SplashArt.Droplet, Mathf.Clamp01(t * 2f));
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
        string cleared = _controller.StagesCleared.ToString();
        if (showResults)
            _modal.Show("GREAT TRY!", cleared, "stages cleared", "PLAY AGAIN", _controller.IsNewBest, 0.8f);
        else
            _modal.Show("PAUSED", cleared, "stages cleared  -  Best " + _controller.BestScore, "KEEP GOING", false, 0f);
    }
}
