using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum ButtonRole { Primary, Secondary, Control }

/// <summary>Builds the runtime uGUI shared by all screens, in a 1080-wide portrait design space.</summary>
public static class UiFactory
{
    public const float Width = 1080f;
    public const float Height = 1920f;

    private static Font _display;
    private static Font _body;

    private static Font Display => _display != null ? _display : _display = Resources.Load<Font>("Fonts/Fredoka-SemiBold");
    private static Font Body => _body != null ? _body : _body = Resources.Load<Font>("Fonts/Nunito-Bold");

    /// <summary>Creates the canvas, background and event system; returns the safe-area root.</summary>
    public static RectTransform CreateScreen(string name)
    {
        if (Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var canvasGo = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(Width, Height);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        Stretch(CreateImage(canvasGo.transform, "Background", ArcadeTheme.Background, 0f).rectTransform);

        var safe = CreateRect(canvasGo.transform, "SafeArea");
        Stretch(safe);
        var root = CreateRect(safe, "Root");
        root.sizeDelta = new Vector2(Width, Height);
        var fitter = safe.gameObject.AddComponent<ScreenFitter>();
        fitter.root = root;
        Canvas.ForceUpdateCanvases();
        fitter.Fit();
        return root;
    }

    public static RectTransform CreateRect(Transform parent, string name)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    /// <summary>Positions a rect by its top-left corner, measured from the parent's top-left.</summary>
    public static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    /// <summary>A full-width band pinned to the top (0), middle (0.5) or bottom (1) of its parent.</summary>
    public static RectTransform CreateBand(Transform parent, string name, float position, float height)
    {
        var band = CreateRect(parent, name);
        band.anchorMin = band.anchorMax = band.pivot = new Vector2(0.5f, 1f - position);
        band.sizeDelta = new Vector2(Width, height);
        return band;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    /// <param name="radius">Corner radius in design units; 0 for square corners.</param>
    public static Image CreateImage(Transform parent, string name, Color color, float radius = ArcadeTheme.Radius)
    {
        var image = CreateRect(parent, name).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        if (radius > 0f) Round(image, UiSprites.Rounded(), radius);
        return image;
    }

    public static void Round(Image image, Sprite sprite, float radius)
    {
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = UiSprites.CornerPixels / radius;
    }

    public static Image CreateIcon(Transform parent, Sprite sprite, float size)
    {
        var icon = CreateImage(parent, "Icon", ArcadeTheme.Text, 0f);
        icon.sprite = sprite;
        icon.rectTransform.sizeDelta = new Vector2(size, size);
        return icon;
    }

    /// <summary>A raised card with a soft shadow.</summary>
    public static Image CreateCard(Transform parent, string name, float x, float y, float width, float height)
    {
        var holder = CreateRect(parent, name);
        Place(holder, x, y, width, height);
        var shadow = CreateImage(holder, "Shadow", ArcadeTheme.Shadow, ArcadeTheme.CardRadius);
        Place(shadow.rectTransform, 0, 12, width, height);
        var face = CreateImage(holder, "Face", ArcadeTheme.Well, ArcadeTheme.CardRadius);
        Stretch(face.rectTransform);
        return face;
    }

    /// <summary>Headings, numbers and buttons use the display font; everything else the body font.</summary>
    public static Text CreateText(Transform parent, string content, int size, Color color, bool display = true)
    {
        var text = CreateRect(parent, "Text").gameObject.AddComponent<Text>();
        text.font = display ? Display : Body;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    /// <summary>A rounded button with press feedback. The label may be empty for icon buttons.</summary>
    public static Button CreateButton(Transform parent, string name, string label, ButtonRole role,
                                      int size = ArcadeTheme.ButtonSize)
    {
        var color = role == ButtonRole.Primary ? ArcadeTheme.Primary
            : role == ButtonRole.Secondary ? ArcadeTheme.Secondary : ArcadeTheme.Control;
        var image = CreateImage(parent, name, color);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        // Keyboard keys drive the game, so buttons must not keep selection and react to Space/Enter.
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        image.gameObject.AddComponent<PressFeedback>();
        if (label.Length > 0)
            Stretch(CreateText(image.transform, label, size, ArcadeTheme.Text).rectTransform);
        return button;
    }

    /// <summary>A small panel with a caption above a value; returns the value text.</summary>
    public static Text CreateStatTile(Transform parent, string title, float x, float y, float width, float height,
                                      int valueSize = ArcadeTheme.ValueSize)
    {
        var panel = CreateImage(parent, title + "Panel", ArcadeTheme.Panel);
        Place(panel.rectTransform, x, y, width, height);
        Place(CreateText(panel.transform, title, ArcadeTheme.LabelSize, ArcadeTheme.TextMuted, false).rectTransform,
            0, 8, width, 52);
        var value = CreateText(panel.transform, "0", valueSize, ArcadeTheme.Text);
        Place(value.rectTransform, 0, 60, width, height - 64);
        return value;
    }
}
