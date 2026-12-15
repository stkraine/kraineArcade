using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>A round pad to tilt the board with when the phone's tilt is off: drag from the middle toward where the marble should roll.</summary>
public class TiltPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const float DeadZone = 0.12f;

    public RectTransform Knob;
    /// <summary>Which way to tilt, length 0 to 1: x leans right and y leans down the screen.</summary>
    public Vector2 Value { get; private set; }

    public void OnPointerDown(PointerEventData eventData) => Track(eventData);
    public void OnDrag(PointerEventData eventData) => Track(eventData);

    public void OnPointerUp(PointerEventData eventData)
    {
        Value = Vector2.zero;
        if (Knob != null) Knob.anchoredPosition = Vector2.zero;
    }

    /// <summary>
    /// How far from the middle of the pad a touch is, as a length of 0 to 1. The point is measured from the
    /// pad's pivot, which is its top-left corner here, so the middle of the pad has to be subtracted first.
    /// </summary>
    public static Vector2 Offset(Rect rect, Vector2 local) =>
        Vector2.ClampMagnitude((local - rect.center) / (rect.width / 2f), 1f);

    private void Track(PointerEventData eventData)
    {
        var pad = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(pad, eventData.position,
                eventData.pressEventCamera, out var local)) return;
        var offset = Offset(pad.rect, local);
        if (Knob != null) Knob.anchoredPosition = offset * pad.rect.width * 0.32f;
        Value = offset.magnitude < DeadZone ? Vector2.zero : new Vector2(offset.x, -offset.y);
    }

    private void OnDisable() => Value = Vector2.zero;
}
