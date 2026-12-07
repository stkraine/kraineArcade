using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Reports where on the field a finger touched, in field units (y down).</summary>
public class ArenaTap : MonoBehaviour, IPointerDownHandler
{
    public Action<Vector2> Tapped;

    public void OnPointerDown(PointerEventData eventData)
    {
        var field = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(field, eventData.position,
                eventData.pressEventCamera, out var local)) return;
        Tapped?.Invoke(new Vector2(
            (local.x - field.rect.xMin) / field.rect.width * SplashWorld.Width,
            (field.rect.yMax - local.y) / field.rect.height * SplashWorld.Height));
    }
}
