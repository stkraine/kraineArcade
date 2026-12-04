using UnityEngine;

/// <summary>
/// Runs Sudoku: the selected cell, input and saving. Each level keeps its own unfinished puzzle.
/// <see cref="SudokuView"/> draws it. The score is the number of puzzles ever solved.
/// </summary>
[RequireComponent(typeof(SudokuView))]
public class SudokuGameController : GameShell
{
    private const string LevelKey = "Sudoku.Level";

    public SudokuBoard Board { get; private set; }
    /// <summary>The cell numbers go into, or -1.</summary>
    public int Selected { get; private set; }
    public int LevelIndex => Mathf.Clamp(PlayerPrefs.GetInt(LevelKey, 0), 0, SudokuLevel.All.Length - 1);

    public override string GameId => SudokuEntry.Id;
    public override int CurrentScore => _solvedBefore + (IsOver ? 1 : 0);
    public override bool IsOver => Board != null && Board.IsSolved;

    public static string SaveKey(int level) => "Sudoku.Saved." + level;

    private SudokuView _view;
    private int _solvedBefore;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        _view = GetComponent<SudokuView>();
        _view.Build(this);
        Open();
    }

    /// <summary>Resumes this level's unfinished puzzle, or makes a new one.</summary>
    public void Open()
    {
        var level = SudokuLevel.All[LevelIndex];
        Board = SudokuBoard.Load(level, PlayerPrefs.GetString(SaveKey(LevelIndex), ""));
        if (Board == null || Board.IsSolved)
        {
            Board = SudokuGenerator.Create(level);
            Save();
        }
        Selected = -1;
        _solvedBefore = BestScores.Get(GameId);
        BeginRun();
        _view.OnOpen();
    }

    public void NextLevel()
    {
        PlayerPrefs.SetInt(LevelKey, (LevelIndex + 1) % SudokuLevel.All.Length);
        Open();
        // Stay in the menu so the other levels can be tapped through.
        SetPaused(true);
    }

    public void Select(int cell)
    {
        if (IsPaused || IsOver) return;
        Selected = Board.IsGiven(cell) ? -1 : cell;
    }

    /// <summary>Writes a number into the selected cell, or erases it with 0.</summary>
    public void Enter(int value)
    {
        if (IsPaused || Selected < 0 || !Board.Set(Selected, value)) return;
        if (IsOver)
        {
            PlayerPrefs.DeleteKey(SaveKey(LevelIndex));
            ArcadeFeedback.Play(UiCue.GameOver);
            TrackScore();
        }
        else Save();
    }

    private void Save()
    {
        PlayerPrefs.SetString(SaveKey(LevelIndex), Board.Save());
        PlayerPrefs.Save();
    }

    private void Update()
    {
        UpdateShell();

        for (int value = 1; value <= 9; value++)
            if (Input.GetKeyDown(KeyCode.Alpha0 + value) || Input.GetKeyDown(KeyCode.Keypad0 + value)) Enter(value);
        if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete)) Enter(0);

        _view.Render();
    }
}
