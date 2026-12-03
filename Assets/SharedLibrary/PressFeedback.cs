using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Squash and darken while pressed, then spring back with a slight overshoot.</summary>
public class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private const float PressTime = 0.06f;
    private const float ReleaseTime = 0.14f;

    private Image _image;
    private Color _color;
    private Vector2 _home;
    private bool _down;
    private float _time = float.MaxValue;

    private void Awake() => _image = GetComponent<Image>();

    public void OnPointerDown(PointerEventData eventData) => SetPressed(true);
    public void OnPointerUp(PointerEventData eventData) => SetPressed(false);
    public void OnPointerExit(PointerEventData eventData) => SetPressed(false);

    public void SetPressed(bool pressed)
    {
        if (pressed == _down) return;
        // Capture the resting look only when the button is fully at rest.
        if (pressed && _time > ReleaseTime)
        {
            _color = _image.color;
            _home = ((RectTransform)transform).anchoredPosition;
        }
        _down = pressed;
        _time = 0f;
        if (pressed) ArcadeFeedback.Play(UiCue.Press);
        _image.color = pressed ? Color.Lerp(_color, ArcadeTheme.Text, 0.12f) : _color;
    }

    private void SetScale(float scale)
    {
        // Scale about the center although the rect may be anchored by a corner.
        var rect = (RectTransform)transform;
        var toCenter = Vector2.Scale(new Vector2(0.5f, 0.5f) - rect.pivot, rect.rect.size);
        rect.localScale = Vector3.one * scale;
        rect.anchoredPosition = _home + toCenter * (1f - scale);
    }

    private void Update()
    {
        float duration = _down ? PressTime : ReleaseTime;
        if (_time > duration) return;
        _time += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(_time / duration);
        float scale = _down
            ? Mathf.Lerp(1f, 0.96f, t)
            : Mathf.Lerp(0.96f, 1f, t) + Mathf.Sin(t * Mathf.PI) * 0.015f;
        SetScale(ArcadeFeedback.ReduceMotion ? 1f : scale);
    }

    private void OnDisable()
    {
        if (_image == null || _time > ReleaseTime) return;
        _image.color = _color;
        SetScale(1f);
        _down = false;
        _time = float.MaxValue;
    }
}
