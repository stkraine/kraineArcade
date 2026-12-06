using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Reports one swipe per touch: the direction of the first clear drag.</summary>
public class MergeSwipe : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    private const float Threshold = 60f; // screen pixels at 1080 wide

    public event Action<MergeDirection> Swiped;
    private Vector2 _start;
    private bool _used;

    public void OnPointerDown(PointerEventData eventData)
    {
        _start = eventData.position;
        _used = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_used) return;
        Vector2 delta = eventData.position - _start;
        if (delta.magnitude < Threshold * Screen.width / UiFactory.Width) return;
        _used = true;
        Swiped?.Invoke(ToDirection(delta));
    }

    public static MergeDirection ToDirection(Vector2 delta) => Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
        ? (delta.x > 0 ? MergeDirection.Right : MergeDirection.Left)
        : (delta.y > 0 ? MergeDirection.Up : MergeDirection.Down);
}
