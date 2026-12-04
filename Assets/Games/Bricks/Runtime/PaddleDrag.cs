using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Reports where along the field the finger is, and when it lifts.</summary>
public class PaddleDrag : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform Field;
    public Action<float> Moved;
    public Action Released;

    public void OnPointerDown(PointerEventData eventData) => Report(eventData);
    public void OnDrag(PointerEventData eventData) => Report(eventData);
    public void OnPointerUp(PointerEventData eventData) => Released?.Invoke();

    private void Report(PointerEventData eventData)
    {
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(Field, eventData.position,
                eventData.pressEventCamera, out var local))
            Moved?.Invoke((local.x - Field.rect.xMin) / Field.rect.width * BrickGame.Width);
    }
}
