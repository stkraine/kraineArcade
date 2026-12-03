using UnityEngine;

/// <summary>
/// Keeps the screen root inside the device safe area. The root is at least 1080x1920 design units;
/// it grows on taller screens, so headers pin to the top and controls to the bottom,
/// and scales down when the safe area is smaller than the design.
/// </summary>
public class ScreenFitter : MonoBehaviour
{
    public RectTransform root;

    private void LateUpdate() => Fit();

    public void Fit()
    {
        var safe = (RectTransform)transform;
        Rect area = Screen.safeArea;
        safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
        safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);

        Vector2 size = safe.rect.size;
        if (size.x <= 0f || size.y <= 0f) return;
        float scale = Mathf.Min(1f, size.x / UiFactory.Width, size.y / UiFactory.Height);
        root.localScale = Vector3.one * scale;
        root.sizeDelta = new Vector2(UiFactory.Width, Mathf.Max(UiFactory.Height, size.y / scale));
    }
}
