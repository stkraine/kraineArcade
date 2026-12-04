using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Reports swipe directions; one drag can steer several times.</summary>
public class SwipeArea : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    private const float Threshold = 40f; // screen pixels at 1080 wide

    public event Action<Vector2Int> Swiped;
    private Vector2 _anchor;

    public void OnPointerDown(PointerEventData eventData) => _anchor = eventData.position;

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 delta = eventData.position - _anchor;
        if (delta.magnitude < Threshold * Screen.width / UiFactory.Width) return;
        _anchor = eventData.position;
        Swiped?.Invoke(ToDirection(delta));
    }

    public static Vector2Int ToDirection(Vector2 delta) => Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
        ? (delta.x > 0 ? Vector2Int.right : Vector2Int.left)
        : (delta.y > 0 ? Vector2Int.up : Vector2Int.down);
}
