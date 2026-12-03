using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The arcade's main menu: a scrolling list with one card per game.
/// Add new games to <see cref="Games"/>.
/// </summary>
public class HomeScreenController : MonoBehaviour
{
    private static readonly List<GameInfo> Games = new List<GameInfo>
    {
        new GameInfo { Id = "Tetris", Title = "Tetris", Scene = SceneNames.Tetris, DrawArt = TetrisArt.Draw },
    };

    private void Start()
    {
        Application.targetFrameRate = 60;
        var root = UiFactory.CreateScreen("HomeScreenCanvas");

        var header = UiFactory.CreateBand(root, "Header", 0f, 420);
        UiFactory.Place(UiFactory.CreateText(header, "Kraine Arcade", ArcadeTheme.TitleSize, ArcadeTheme.Text).rectTransform,
            0, 130, UiFactory.Width, 140);
        UiFactory.Place(UiFactory.CreateText(header, "Select a game to play", ArcadeTheme.BodySize,
            ArcadeTheme.TextMuted, false).rectTransform, 0, 280, UiFactory.Width, 70);

        BuildList(root);
    }

    private static void BuildList(RectTransform root)
    {
        var viewport = UiFactory.CreateImage(root, "GameList", ArcadeTheme.Transparent, 0f);
        viewport.raycastTarget = true;
        UiFactory.Stretch(viewport.rectTransform);
        viewport.rectTransform.offsetMax = new Vector2(0, -440);
        viewport.gameObject.AddComponent<RectMask2D>();

        var content = UiFactory.CreateRect(viewport.transform, "Content");
        float height = Games.Count * (GameCard.Height + 40) + 140;
        UiFactory.Place(content, 0, 0, UiFactory.Width, height);

        float x = (UiFactory.Width - GameCard.Width) / 2f;
        for (int i = 0; i < Games.Count; i++)
        {
            var game = Games[i];
            var card = GameCard.Create(content, game, x, 20 + i * (GameCard.Height + 40));
            card.onClick.AddListener(() => SceneManager.LoadScene(game.Scene));
        }
        UiFactory.Place(UiFactory.CreateText(content, "More games coming soon", ArcadeTheme.BodySize,
            ArcadeTheme.TextMuted, false).rectTransform, 0, height - 100, UiFactory.Width, 70);

        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
    }

    private void Update()
    {
        // Escape is the Android back button.
        if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
    }
}
