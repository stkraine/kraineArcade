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

    private void Track(PointerEventData eventData)
    {
        var strip = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(strip, eventData.position,
                eventData.pressEventCamera, out var local)) return;
        float offset = Mathf.Clamp(local.x / (strip.rect.width / 2f), -1f, 1f);
        if (Knob != null) Knob.anchoredPosition = new Vector2(offset * strip.rect.width * 0.4f, 0f);
        Value = Mathf.Abs(offset) < DeadZone ? 0f : offset;
    }

    private void OnDisable() => Value = 0f;
}
