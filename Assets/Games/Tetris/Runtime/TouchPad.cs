using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A group of touch keys that act on press. A finger can slide from one key to the next.
/// </summary>
public class TouchPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private class Key
    {
        public RectTransform Rect;
        public Action Pressed;
    }

    private readonly List<Key> _keys = new List<Key>();
    private readonly Dictionary<int, Key> _held = new Dictionary<int, Key>();

    public void Add(RectTransform rect, Action pressed = null) => _keys.Add(new Key { Rect = rect, Pressed = pressed });

    public bool IsHeld(RectTransform rect)
    {
        foreach (var key in _held.Values)
            if (key.Rect == rect) return true;
        return false;
    }

    public void OnPointerDown(PointerEventData eventData) => Track(eventData);
    public void OnDrag(PointerEventData eventData) => Track(eventData);
    public void OnPointerUp(PointerEventData eventData) => Release(eventData.pointerId);

    /// <summary>Presses and releases a key at once; used by tests.</summary>
    public void Tap(RectTransform rect)
    {
        foreach (var key in _keys)
            if (key.Rect == rect) key.Pressed?.Invoke();
    }

    private void Track(PointerEventData eventData)
    {
        Key under = null;
        foreach (var key in _keys)
            if (RectTransformUtility.RectangleContainsScreenPoint(key.Rect, eventData.position, eventData.pressEventCamera))
                under = key;

        _held.TryGetValue(eventData.pointerId, out var current);
        if (under == current) return;
        Release(eventData.pointerId);
        if (under == null) return;
        _held[eventData.pointerId] = under;
        under.Rect.GetComponent<PressFeedback>()?.SetPressed(true);
        under.Pressed?.Invoke();
    }

    private void Release(int pointerId)
    {
        if (!_held.TryGetValue(pointerId, out var key)) return;
        _held.Remove(pointerId);
        key.Rect.GetComponent<PressFeedback>()?.SetPressed(false);
    }

    private void OnDisable()
    {
        foreach (var id in new List<int>(_held.Keys))
            Release(id);
    }
}
