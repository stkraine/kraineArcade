using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds the runtime uGUI shared by all screens. Screens are laid out in a fixed
/// 1080x1920 portrait design space that is centered in the device safe area.
/// </summary>
public static class UiFactory
{
    public const float Width = 1080f;
    public const float Height = 1920f;

    public static readonly Color Background = new Color32(14, 17, 28, 255);
    public static readonly Color Panel = new Color32(27, 33, 52, 255);
    public static readonly Color Accent = new Color32(66, 118, 232, 255);
    public static readonly Color Muted = new Color32(145, 156, 184, 255);

    /// <summary>Creates camera-independent canvas, background and event system; returns the design root.</summary>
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

        Stretch(CreateImage(canvasGo.transform, "Background", Background).rectTransform);

        var safe = CreateRect(canvasGo.transform, "SafeArea");
        Stretch(safe);
        Rect area = Screen.safeArea;
        safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
        safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);

        var root = CreateRect(safe, "Root");
        root.sizeDelta = new Vector2(Width, Height);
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

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public static Image CreateImage(Transform parent, string name, Color color)
    {
        var image = CreateRect(parent, name).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static Text CreateText(Transform parent, string content, int size, Color color,
                                  FontStyle style = FontStyle.Bold)
    {
        var text = CreateRect(parent, "Text").gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    public static Button CreateButton(Transform parent, string name, string label, Color color, int size)
    {
        var image = CreateImage(parent, name, color);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        // Keyboard keys drive the game, so buttons must not keep selection and react to Space/Enter.
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        Stretch(CreateText(image.transform, label, size, Color.white).rectTransform);
        return button;
    }
}
