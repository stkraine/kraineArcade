using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The shared pause and results pop-up: a light fade, a card that eases in, and buttons that
/// can ignore taps briefly so a late tap does not skip the results.
/// </summary>
public class ArcadeModal : MonoBehaviour
{
    private const float FadeTime = 0.15f;
    private const float GrowTime = 0.25f;

    private CanvasGroup _group;
    private RectTransform _card;
    private Text _title, _score, _detail, _primaryLabel;
    private GameObject _badge, _toggles;
    private Button _primary, _secondary;
    private float _age;
    private float _inputDelay;

    public static ArcadeModal Create(Transform screenRoot, Action primary, Action secondary)
    {
        // Oversized so the fade also covers the margins around the safe-area root.
        var shade = UiFactory.CreateImage(screenRoot, "Modal", ArcadeTheme.Overlay, 0f);
        shade.raycastTarget = true; // blocks the controls underneath
        UiFactory.Stretch(shade.rectTransform);
        shade.rectTransform.offsetMin = new Vector2(-1000, -1000);
        shade.rectTransform.offsetMax = new Vector2(1000, 1000);

        var modal = shade.gameObject.AddComponent<ArcadeModal>();
        modal._group = shade.gameObject.AddComponent<CanvasGroup>();

        modal._card = UiFactory.CreateRect(shade.transform, "CardHolder");
        modal._card.sizeDelta = new Vector2(760, 1040);
        var card = UiFactory.CreateCard(modal._card, "Card", 0, 0, 760, 1040).transform;

        modal._title = Label(card, "", ArcadeTheme.HeadingSize, ArcadeTheme.Text, 50, 110, true);
        modal._score = Label(card, "", ArcadeTheme.ScoreSize, ArcadeTheme.Text, 180, 120, true);
        modal._detail = Label(card, "", ArcadeTheme.BodySize, ArcadeTheme.TextMuted, 305, 60, false);

        var badge = UiFactory.CreateImage(card, "Badge", ArcadeTheme.Highlight);
        UiFactory.Place(badge.rectTransform, 190, 385, 380, 80);
        badge.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        badge.rectTransform.anchoredPosition = new Vector2(380, -425);
        UiFactory.Stretch(UiFactory.CreateText(badge.transform, "NEW BEST!", 48, ArcadeTheme.Text).rectTransform);
        modal._badge = badge.gameObject;

        modal._primary = UiFactory.CreateButton(card, "PrimaryButton", " ", ButtonRole.Primary);
        UiFactory.Place((RectTransform)modal._primary.transform, 130, 500, 500, 150);
        modal._primary.onClick.AddListener(() => primary());
        modal._primaryLabel = modal._primary.GetComponentInChildren<Text>();

        modal._secondary = UiFactory.CreateButton(card, "MainMenuButton", "MAIN MENU", ButtonRole.Secondary);
        UiFactory.Place((RectTransform)modal._secondary.transform, 130, 680, 500, 150);
        modal._secondary.onClick.AddListener(() => secondary());

        var toggles = UiFactory.CreateRect(card, "Toggles");
        UiFactory.Place(toggles, 0, 870, 760, 130);
        modal._toggles = toggles.gameObject;

        shade.gameObject.SetActive(false);
        return modal;
    }

    private static Text Label(Transform card, string text, int size, Color color, float y, float height, bool display)
    {
        var label = UiFactory.CreateText(card, text, size, color, display);
        UiFactory.Place(label.rectTransform, 0, y, 760, height);
        return label;
    }

    /// <summary>Adds an on/off setting. A card holds up to two settings along its bottom.</summary>
    public void AddToggle(string label, Func<bool> get, Action<bool> set) =>
        AddChoice(label, () => label + (get() ? ": ON" : ": OFF"), () => set(!get()));

    /// <summary>Adds a setting whose button shows <paramref name="text"/> and calls next when tapped.</summary>
    public void AddChoice(string name, Func<string> text, Action next)
    {
        int index = _toggles.transform.childCount;
        var button = UiFactory.CreateButton(_toggles.transform, name, " ", ButtonRole.Control, 36);
        UiFactory.Place((RectTransform)button.transform, 40 + index * 350, 0, 330, 130);
        var label = button.GetComponentInChildren<Text>();
        label.text = text();
        button.onClick.AddListener(() =>
        {
            next();
            label.text = text();
        });
    }

    public bool IsOpen => gameObject.activeSelf;
    public bool AcceptsInput => _age >= _inputDelay;

    public void Show(string title, string score, string detail, string primaryLabel, bool newBest, float inputDelay)
    {
        _title.text = title;
        _score.text = score;
        _detail.text = detail;
        _primaryLabel.text = primaryLabel;
        _badge.SetActive(newBest);
        _inputDelay = inputDelay;
        _age = 0f;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Animate();
    }

    public void Hide() => gameObject.SetActive(false);

    private void Update()
    {
        _age += Time.unscaledDeltaTime;
        Animate();
    }

    private void Animate()
    {
        bool still = ArcadeFeedback.ReduceMotion;
        _group.alpha = still ? 1f : Mathf.Clamp01(_age / FadeTime);
        float grow = still ? 1f : Mathf.SmoothStep(0f, 1f, _age / GrowTime);
        _card.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, grow);
        float pop = still ? 0f : Mathf.Sin(Mathf.Clamp01((_age - GrowTime) / 0.3f) * Mathf.PI) * 0.18f;
        _badge.transform.localScale = Vector3.one * (1f + pop);
        _primary.interactable = _secondary.interactable = AcceptsInput;
    }
}
