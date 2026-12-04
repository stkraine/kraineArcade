using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Acts as soon as a finger touches, rather than on release.</summary>
public class TouchDown : MonoBehaviour, IPointerDownHandler
{
    public Action Pressed;

    public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke();
}
