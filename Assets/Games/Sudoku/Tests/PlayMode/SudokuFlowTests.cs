using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SudokuFlowTests
{
    private static readonly string[] IntKeys = { "Sudoku.Level", BestScores.Key("Sudoku") };
    private int[] _ints;
    private string[] _saves;

    [SetUp]
    public void Save()
    {
        _ints = IntKeys.Select(k => PlayerPrefs.GetInt(k, 0)).ToArray();
        _saves = SudokuLevel.All.Select((_, i) => PlayerPrefs.GetString(SudokuGameController.SaveKey(i), "")).ToArray();
        foreach (var key in IntKeys) PlayerPrefs.DeleteKey(key);
        for (int i = 0; i < _saves.Length; i++) PlayerPrefs.DeleteKey(SudokuGameController.SaveKey(i));
    }

    [TearDown]
    public void Restore()
    {
        for (int i = 0; i < _ints.Length; i++) PlayerPrefs.SetInt(IntKeys[i], _ints[i]);
        for (int i = 0; i < _saves.Length; i++) PlayerPrefs.SetString(SudokuGameController.SaveKey(i), _saves[i]);
    }

    [UnityTest]
    public IEnumerator ResumeAfterQuitSolveAndChangeLevel()
    {
        yield return Open();
        var controller = Object.FindAnyObjectByType<SudokuGameController>();
        int empty = Enumerable.Range(0, 16).First(i => !controller.Board.IsGiven(i));
        Click("Cell" + empty);
        Click("Number1");
        string progress = controller.Board.Save();

        Click("PauseButton");
        yield return null;
        Click("MainMenuButton");
        yield return null;
        yield return Open();
        controller = Object.FindAnyObjectByType<SudokuGameController>();
        Assert.AreEqual(progress, controller.Board.Save(), "The unfinished puzzle should be resumed.");

        // Cycle through every level and back without losing the first puzzle.
        Click("PauseButton");
        yield return null;
        for (int i = 0; i < SudokuLevel.All.Length; i++)
        {
            Click("LevelChoice");
            yield return null;
            Assert.IsTrue(controller.IsPaused);
        }
        Assert.AreEqual(progress, controller.Board.Save());
        Click("PrimaryButton");
        yield return null;

        Solve(controller);
        Assert.IsTrue(controller.IsOver);
        Assert.AreEqual(1, BestScores.Get("Sudoku"));
        yield return new WaitForSecondsRealtime(1.5f);
        Click("PrimaryButton"); // NEW PUZZLE
        yield return null;
        Assert.IsFalse(controller.IsOver);
        Assert.AreEqual(1, controller.BestScore);
    }

    private static IEnumerator Open()
    {
        SceneManager.LoadScene(SceneNames.Home);
        yield return null;
        yield return null;
        Click("PlaySudokuButton");
        yield return null;
        yield return null;
    }

    // Puzzles need no guessing, so filling any square that has a single choice always finishes.
    private static void Solve(SudokuGameController controller)
    {
        var board = controller.Board;
        for (int i = 0; i < board.CellCount; i++)
            if (!board.IsGiven(i))
            {
                controller.Select(i);
                controller.Enter(0);
            }
        var answer = Enumerable.Range(0, board.CellCount).Select(board.Value).ToArray();
        Assert.IsTrue(Fill(board.Level, answer, 0));
        for (int i = 0; i < board.CellCount; i++)
            if (!board.IsGiven(i))
            {
                controller.Select(i);
                controller.Enter(answer[i]);
            }
    }

    private static bool Fill(SudokuLevel level, int[] grid, int cell)
    {
        if (cell == grid.Length) return true;
        if (grid[cell] != 0) return Fill(level, grid, cell + 1);
        for (int value = 1; value <= level.Size; value++)
        {
            if (Enumerable.Range(0, grid.Length).Any(o => grid[o] == value && SudokuBoard.SharesUnit(level, cell, o)))
                continue;
            grid[cell] = value;
            if (Fill(level, grid, cell + 1)) return true;
            grid[cell] = 0;
        }
        return false;
    }

    private static void Click(string name)
    {
        var button = Object.FindObjectsByType<Button>().First(b => b.name == name);
        Assert.IsTrue(button.interactable, name);
        button.onClick.Invoke();
    }
}
