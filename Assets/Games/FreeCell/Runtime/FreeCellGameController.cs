using UnityEngine;

/// <summary>
/// Runs FreeCell: tap a card then where it goes, or tap it twice to send it to the best place.
/// The score is the number of games won. <see cref="FreeCellView"/> draws it.
/// </summary>
[RequireComponent(typeof(FreeCellView))]
public class FreeCellGameController : GameShell
{
    private const float FinishInterval = 0.07f;

    public FreeCellGame Game { get; private set; }
    public int SelectedPile { get; private set; } = -1;
    public int SelectedIndex { get; private set; }
    public bool IsFinishing { get; private set; }

    public override string GameId => FreeCellEntry.Id;
    public override int CurrentScore => _wonBefore + (IsOver ? 1 : 0);
    public override bool IsOver => Game != null && Game.IsWon;

    private readonly System.Random _random = new System.Random();
    private FreeCellView _view;
    private int _wonBefore;
    private float _finishTimer;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<FreeCellView>();
        _view.Build(this);
        Restart();
    }

    public void Restart() => Begin(new FreeCellGame(_random));

    /// <summary>Starts from a given deal; also used by tests.</summary>
    public void Begin(FreeCellGame game)
    {
        Game = game;
        SelectedPile = -1;
        IsFinishing = false;
        _wonBefore = BestScores.Get(GameId);
        BeginRun();
        _view.OnRestart();
    }

    /// <summary>A tap on a card, or on an empty pile with index -1.</summary>
    public void Tap(int pile, int index)
    {
        if (IsPaused || IsOver || IsFinishing) return;
        if (SelectedPile >= 0)
        {
            bool same = SelectedPile == pile && SelectedIndex == index;
            int target = same ? Game.BestTarget(pile, index) : pile;
            if (target >= 0 && Game.Move(SelectedPile, SelectedIndex, target))
            {
                SelectedPile = -1;
                Changed();
                return;
            }
            if (same)
            {
                SelectedPile = -1;
                _view.Refresh();
                return;
            }
        }
        SelectedPile = index >= 0 && Game.CanLift(pile, index) ? pile : -1;
        SelectedIndex = index;
        _view.Refresh();
    }

    public void Undo()
    {
        if (IsPaused || IsFinishing || !Game.CanUndo) return;
        Game.Undo();
        SelectedPile = -1;
        _view.Refresh();
    }

    public void Finish()
    {
        if (IsPaused || !Game.CanFinish) return;
        SelectedPile = -1;
        IsFinishing = true;
        _finishTimer = 0f;
    }

    private void Changed()
    {
        ArcadeFeedback.Play(Game.IsWon ? UiCue.NewBest : UiCue.Lock);
        // Record a win at once, in case the app is closed before the next frame.
        TrackScore();
        _view.Refresh();
    }

    private void Update()
    {
        UpdateShell();

        if (IsFinishing && !IsPaused)
        {
            _finishTimer += Time.deltaTime;
            if (_finishTimer >= FinishInterval)
            {
                _finishTimer = 0f;
                if (!Game.PlayOneToFoundation()) IsFinishing = false;
                else Changed();
            }
        }

        _view.Render();
    }
}
