using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The arcade's main menu: a scrolling grid of games, grouped by category.
/// Games come from <see cref="GameCatalog"/>.
/// </summary>
public class HomeScreenController : MonoBehaviour
{
    private const int Columns = 3;
    private const float Gap = (UiFactory.Width - Columns * GameCard.Width) / (Columns + 1);
    private const float HeadingHeight = 80f;
    private const float HeaderHeight = 300f;

    private void Start()
    {
        Application.targetFrameRate = 60;
        var root = UiFactory.CreateScreen("HomeScreenCanvas");

        var header = UiFactory.CreateBand(root, "Header", 0f, HeaderHeight);
        UiFactory.Place(UiFactory.CreateText(header, "Kraine Arcade", ArcadeTheme.TitleSize, ArcadeTheme.Text).rectTransform,
            0, 60, UiFactory.Width, 140);
        UiFactory.Place(UiFactory.CreateText(header, "Select a game to play", ArcadeTheme.BodySize,
            ArcadeTheme.TextMuted, false).rectTransform, 0, 200, UiFactory.Width, 70);

        BuildList(root);
    }

    private static void BuildList(RectTransform root)
    {
        var viewport = UiFactory.CreateImage(root, "GameList", ArcadeTheme.Transparent, 0f);
        viewport.raycastTarget = true;
        UiFactory.Stretch(viewport.rectTransform);
        viewport.rectTransform.offsetMax = new Vector2(0, -HeaderHeight);
        viewport.gameObject.AddComponent<RectMask2D>();

        var content = UiFactory.CreateRect(viewport.transform, "Content");
        float y = 0f;
        foreach (GameCategory category in Enum.GetValues(typeof(GameCategory)))
        {
            var games = GameCatalog.All.Where(g => g.Category == category).ToList();
            if (games.Count == 0) continue;

            var heading = UiFactory.CreateText(content, category.ToString().ToUpperInvariant(),
                ArcadeTheme.LabelSize, ArcadeTheme.TextMuted);
            heading.name = category + "Heading";
            heading.alignment = TextAnchor.MiddleLeft;
            UiFactory.Place(heading.rectTransform, Gap + 10, y, UiFactory.Width - 2 * Gap, HeadingHeight);
            y += HeadingHeight;

            for (int i = 0; i < games.Count; i++)
            {
                var game = games[i];
                var card = GameCard.Create(content, game, Gap + i % Columns * (GameCard.Width + Gap),
                    y + i / Columns * (GameCard.Height + Gap));
                card.onClick.AddListener(() => GameHost.Play(game));
            }
            y += (games.Count + Columns - 1) / Columns * (GameCard.Height + Gap);
        }
        UiFactory.Place(UiFactory.CreateText(content, "More games coming soon", ArcadeTheme.BodySize,
            ArcadeTheme.TextMuted, false).rectTransform, 0, y + 20, UiFactory.Width, 70);
        UiFactory.Place(content, 0, 0, UiFactory.Width, y + 130);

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
