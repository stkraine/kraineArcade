using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A tappable home-screen entry: art on the left, title and best score on the right.</summary>
public static class GameCard
{
    public const float Width = 960f;
    public const float Height = 360f;

    public static Button Create(Transform parent, GameInfo game, float x, float y)
    {
        var button = UiFactory.CreateButton(parent, "Play" + game.Id + "Button", "", ButtonRole.Primary);
        var face = button.GetComponent<Image>();
        face.color = ArcadeTheme.Transparent;
        UiFactory.Place((RectTransform)button.transform, x, y, Width, Height);

        var card = UiFactory.CreateCard(button.transform, "Card", 0, 0, Width, Height).transform;
        var art = UiFactory.CreateRect(card, "Art");
        UiFactory.Place(art, 40, 40, 400, 280);
        game.DrawArt(art);

        var title = UiFactory.CreateText(card, game.Title, ArcadeTheme.HeadingSize, ArcadeTheme.Text);
        UiFactory.Place(title.rectTransform, 470, 40, 450, 110);
        // Long names shrink to stay inside the card.
        title.horizontalOverflow = HorizontalWrapMode.Wrap;
        title.verticalOverflow = VerticalWrapMode.Truncate;
        title.resizeTextForBestFit = true;
        title.resizeTextMaxSize = ArcadeTheme.HeadingSize;
        var best = UiFactory.CreateText(card, "Best  " + BestScores.Get(game.Id), ArcadeTheme.BodySize,
            ArcadeTheme.TextMuted, false);
        UiFactory.Place(best.rectTransform, 460, 150, 460, 60);

        var play = UiFactory.CreateImage(card, "Play", ArcadeTheme.Primary);
        UiFactory.Place(play.rectTransform, 540, 230, 300, 100);
        UiFactory.Stretch(UiFactory.CreateText(play.transform, "PLAY", ArcadeTheme.ButtonSize, ArcadeTheme.Text).rectTransform);
        return button;
    }
}

public class GameInfo
{
    public string Id;
    public string Title;
    public string Scene;
    public Action<RectTransform> DrawArt;
}
