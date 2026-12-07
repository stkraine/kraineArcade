using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>A round thumb pad: drag from the middle to say which way to drive.</summary>
public class StickPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const float DeadZone = 0.15f;

    public RectTransform Knob;
    /// <summary>The direction to drive, with length 0 to 1; x points right and y points down the screen.</summary>
    public Vector2 Value { get; private set; }

    public void OnPointerDown(PointerEventData eventData) => Track(eventData);
    public void OnDrag(PointerEventData eventData) => Track(eventData);

    public void OnPointerUp(PointerEventData eventData)
    {
        Value = Vector2.zero;
        if (Knob != null) Knob.anchoredPosition = Vector2.zero;
    }

    private void Track(PointerEventData eventData)
    {
        var pad = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(pad, eventData.position,
                eventData.pressEventCamera, out var local)) return;
        var offset = Vector2.ClampMagnitude(local / (pad.rect.width / 2f), 1f);
        if (Knob != null) Knob.anchoredPosition = offset * pad.rect.width * 0.32f;
        Value = offset.magnitude < DeadZone ? Vector2.zero : new Vector2(offset.x, -offset.y);
    }

    private void OnDisable() => Value = Vector2.zero;
}
