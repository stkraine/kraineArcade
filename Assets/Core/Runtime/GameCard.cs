using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A tappable home-screen tile: art on top, then the title and best score.</summary>
public static class GameCard
{
    public const float Width = 320f;
    public const float Height = 360f;

    private const float ArtScale = 0.7f; // games draw into 400x280

    public static Button Create(Transform parent, GameInfo game, float x, float y)
    {
        var button = UiFactory.CreateButton(parent, "Play" + game.Id + "Button", "", ButtonRole.Primary);
        var face = button.GetComponent<Image>();
        face.color = ArcadeTheme.Transparent;
        UiFactory.Place((RectTransform)button.transform, x, y, Width, Height);

        var card = UiFactory.CreateCard(button.transform, "Card", 0, 0, Width, Height).transform;
        var art = UiFactory.CreateRect(card, "Art");
        UiFactory.Place(art, (Width - 400 * ArtScale) / 2f, 24, 400, 280);
        art.localScale = new Vector3(ArtScale, ArtScale, 1f);
        game.DrawArt(art);

        Line(card, game.Title, 44, ArcadeTheme.Text, true, 232, 64);
        int score = BestScores.Get(game.Id);
        Line(card, game.BestLabel?.Invoke(score) ?? "Best  " + score, 32, ArcadeTheme.TextMuted, false, 296, 44);
        return button;
    }

    // Long text shrinks to stay inside the tile.
    private static void Line(Transform card, string content, int size, Color color, bool display, float y, float height)
    {
        var text = UiFactory.CreateText(card, content, size, color, display);
        UiFactory.Place(text.rectTransform, 12, y, Width - 24, height);
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 20;
        text.resizeTextMaxSize = size;
    }
}
