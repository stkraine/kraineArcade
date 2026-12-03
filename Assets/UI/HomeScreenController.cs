using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The arcade's main menu. Builds its UI at runtime and opens the selected game's scene.
/// </summary>
public class HomeScreenController : MonoBehaviour
{
    public Button PlayTetrisButton { get; private set; }

    private void Start()
    {
        Application.targetFrameRate = 60;
        var root = UiFactory.CreateScreen("HomeScreenCanvas");

        UiFactory.Place(UiFactory.CreateText(root, "Kraine Arcade", 104, Color.white).rectTransform,
            0, 220, UiFactory.Width, 140);
        UiFactory.Place(UiFactory.CreateText(root, "Select a game to play", 44, UiFactory.Muted, FontStyle.Normal).rectTransform,
            0, 370, UiFactory.Width, 70);

        var card = UiFactory.CreateImage(root, "TetrisCard", UiFactory.Panel).rectTransform;
        UiFactory.Place(card, 140, 560, 800, 760);

        // Logo: a T piece and an S piece.
        DrawBlocks(card, TetrominoType.T, 160, 90);
        DrawBlocks(card, TetrominoType.S, 400, 170);

        UiFactory.Place(UiFactory.CreateText(card, "Tetris", 80, Color.white).rectTransform, 0, 370, 800, 100);
        int best = PlayerPrefs.GetInt(TetrisGameController.BestScoreKey, 0);
        UiFactory.Place(UiFactory.CreateText(card, "Best score  " + best, 40, UiFactory.Muted, FontStyle.Normal).rectTransform,
            0, 480, 800, 60);

        PlayTetrisButton = UiFactory.CreateButton(card, "PlayTetrisButton", "PLAY", UiFactory.Accent, 52);
        UiFactory.Place((RectTransform)PlayTetrisButton.transform, 150, 590, 500, 120);
        PlayTetrisButton.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.Tetris));

        UiFactory.Place(UiFactory.CreateText(root, "More games coming soon", 36, UiFactory.Muted, FontStyle.Normal).rectTransform,
            0, 1420, UiFactory.Width, 60);
    }

    private void Update()
    {
        // Escape is the Android back button.
        if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
    }

    private static void DrawBlocks(Transform parent, TetrominoType type, float x, float y)
    {
        const float size = 80f;
        foreach (var cell in Tetromino.GetLocalCells(type, RotationState.North))
        {
            var block = UiFactory.CreateImage(parent, "Block", TetrisView.PieceColor(type)).rectTransform;
            UiFactory.Place(block, x + cell.X * size, y + (3 - cell.Y) * size, size - 6, size - 6);
        }
    }
}
