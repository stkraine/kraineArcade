using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>A strip to steer with when tilting is off: touch left of the middle to go left, right to go right.</summary>
public class SteerStrip : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const float DeadZone = 0.08f;

    public RectTransform Knob;
    /// <summary>-1 for full left to 1 for full right.</summary>
    public float Value { get; private set; }

    public void OnPointerDown(PointerEventData eventData) => Track(eventData);
    public void OnDrag(PointerEventData eventData) => Track(eventData);

    public void OnPointerUp(PointerEventData eventData)
    {
        Value = 0f;
        if (Knob != null) Knob.anchoredPosition = Vector2.zero;
    }

    /// <summary>
    /// How far left or right of the middle of the strip a touch is, from -1 to 1. The point is measured from
    /// the strip's pivot, which is its top-left corner here, so the middle has to be subtracted first.
    /// </summary>
    public static float Offset(Rect rect, Vector2 local) =>
        Mathf.Clamp((local.x - rect.center.x) / (rect.width / 2f), -1f, 1f);

    private void Track(PointerEventData eventData)
    {
        var strip = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(strip, eventData.position,
                eventData.pressEventCamera, out var local)) return;
        float offset = Offset(strip.rect, local);
        if (Knob != null) Knob.anchoredPosition = new Vector2(offset * strip.rect.width * 0.4f, 0f);
        Value = Mathf.Abs(offset) < DeadZone ? 0f : offset;
    }

    private void OnDisable() => Value = 0f;
}
