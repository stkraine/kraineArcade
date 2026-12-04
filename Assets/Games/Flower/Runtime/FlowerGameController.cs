using UnityEngine;

/// <summary>
/// Runs Flower Field: digging, marking and the field size. <see cref="FlowerView"/> draws it. The
/// score is the number of fields ever cleared.
/// </summary>
[RequireComponent(typeof(FlowerView))]
public class FlowerGameController : GameShell
{
    private const string SizeKey = "Flower.Size";

    public static readonly (string name, int columns, int rows, int flowers)[] Sizes =
    {
        ("SMALL", 6, 6, 5),
        ("MEDIUM", 8, 8, 10),
        ("LARGE", 9, 11, 18),
    };

    public FlowerField Field { get; private set; }
    /// <summary>When true, taps place markers and do not dig.</summary>
    public bool Marking { get; private set; }
    public int SizeIndex => Mathf.Clamp(PlayerPrefs.GetInt(SizeKey, 0), 0, Sizes.Length - 1);

    public override string GameId => FlowerEntry.Id;
    public override int CurrentScore => _clearedBefore + (Field.IsWon ? 1 : 0);
    public override bool IsOver => Field != null && Field.IsOver;

    private FlowerView _view;
    private int _clearedBefore;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<FlowerView>();
        _view.Build(this);
        Restart();
    }

    public void Restart()
    {
        var size = Sizes[SizeIndex];
        Start(new FlowerField(size.columns, size.rows, size.flowers));
    }

    /// <summary>Plays a particular field; tests use this to know where the flowers are.</summary>
    public void Start(FlowerField field)
    {
        Field = field;
        Marking = false;
        _clearedBefore = BestScores.Get(GameId);
        BeginRun();
        _view.OnRestart();
    }

    public void NextSize()
    {
        PlayerPrefs.SetInt(SizeKey, (SizeIndex + 1) % Sizes.Length);
        Restart();
        // Stay in the menu so the other sizes can be tapped through.
        SetPaused(true);
    }

    public void ToggleMarking()
    {
        if (!IsPaused && !IsOver) Marking = !Marking;
    }

    public void Tap(int cell)
    {
        if (IsPaused) return;
        if (!(Marking ? Field.ToggleMark(cell) : Field.Dig(cell))) return;
        ArcadeFeedback.Play(IsOver ? UiCue.GameOver : UiCue.Lock);
        // Record a cleared field at once, in case the app is closed before the next frame.
        TrackScore();
    }

    private void Update()
    {
        UpdateShell();
        if (Input.GetKeyDown(KeyCode.F)) ToggleMarking();
        _view.Render();
    }
}
