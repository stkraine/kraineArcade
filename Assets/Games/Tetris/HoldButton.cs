using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Reports press and release, for touch controls that act while held.</summary>
public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public event Action Pressed;
    public bool IsHeld { get; private set; }

    public void OnPointerDown(PointerEventData eventData)
    {
        IsHeld = true;
        Pressed?.Invoke();
    }

    public void OnPointerUp(PointerEventData eventData) => IsHeld = false;
    public void OnPointerExit(PointerEventData eventData) => IsHeld = false;
    private void OnDisable() => IsHeld = false;
}
