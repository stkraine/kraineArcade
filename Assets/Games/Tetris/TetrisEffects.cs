using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Short effects over the board: lock flash, drop trail and dip, line clear and score text.</summary>
public class TetrisEffects : MonoBehaviour
{
    private class Effect
    {
        public Graphic Graphic;
        public float Age, Duration;
        public Vector2 Start, Drift;
        public bool Collapse;
        public float Alpha;
    }

    private const float DipTime = 0.12f;
    private const float DipDistance = 6f;

    private readonly List<Effect> _effects = new List<Effect>();
    private RectTransform _board;
    private Vector2 _boardHome;
    private float _dipAge = DipTime;
    private float _cell;

    public void Init(RectTransform board, float cell)
    {
        _board = board;
        _boardHome = board.anchoredPosition;
        _cell = cell;
    }

    private float RowTop(int y) => 7 + (TetrisGuideline.VisibleHeight - 1 - y) * _cell;

    public void Flash(IEnumerable<GridPosition> cells)
    {
        foreach (var c in cells)
        {
            if (c.Y >= TetrisGuideline.VisibleHeight) continue;
            Add(7 + c.X * _cell, RowTop(c.Y), _cell - 2, _cell - 2, Color.white, 0.8f, 0.08f);
        }
    }

    public void Trail(IEnumerable<GridPosition> landed, int distance, Color color)
    {
        if (distance <= 0 || ArcadeFeedback.ReduceMotion) return;
        foreach (var c in landed)
        {
            int top = Mathf.Min(c.Y + distance, TetrisGuideline.VisibleHeight - 1);
            if (top <= c.Y) continue;
            Add(7 + c.X * _cell + _cell * 0.2f, RowTop(top), _cell * 0.6f, (top - c.Y) * _cell, color, 0.35f, 0.12f);
        }
    }

    public void Dip()
    {
        if (!ArcadeFeedback.ReduceMotion) _dipAge = 0f;
    }

    public void ClearRows(IEnumerable<int> rows)
    {
        foreach (var y in rows)
        {
            if (y >= TetrisGuideline.VisibleHeight) continue;
            var effect = Add(7, RowTop(y), TetrisGuideline.VisibleWidth * _cell - 2, _cell - 2, Color.white, 1f, 0.2f);
            effect.Collapse = !ArcadeFeedback.ReduceMotion;
        }
    }

    public void FloatText(string content, int row)
    {
        var text = UiFactory.CreateText(_board, content, 72, ArcadeTheme.Text);
        float top = RowTop(Mathf.Min(row + 2, TetrisGuideline.VisibleHeight - 1));
        UiFactory.Place(text.rectTransform, 0, top, TetrisGuideline.VisibleWidth * _cell, 90);
        _effects.Add(new Effect
        {
            Graphic = text, Duration = 0.8f, Alpha = 1f, Start = text.rectTransform.anchoredPosition,
            Drift = ArcadeFeedback.ReduceMotion ? Vector2.zero : new Vector2(0, 90)
        });
    }

    public void Clear()
    {
        foreach (var effect in _effects)
            Destroy(effect.Graphic.gameObject);
        _effects.Clear();
    }

    private Effect Add(float x, float y, float width, float height, Color color, float alpha, float duration)
    {
        var image = UiFactory.CreateImage(_board, "Effect", color, 12f);
        UiFactory.Place(image.rectTransform, x, y, width, height);
        var effect = new Effect
        {
            Graphic = image, Duration = duration, Alpha = alpha, Start = image.rectTransform.anchoredPosition
        };
        image.canvasRenderer.SetAlpha(alpha);
        _effects.Add(effect);
        return effect;
    }

    private void Update()
    {
        for (int i = _effects.Count - 1; i >= 0; i--)
        {
            var e = _effects[i];
            e.Age += Time.deltaTime;
            float t = Mathf.Clamp01(e.Age / e.Duration);
            e.Graphic.canvasRenderer.SetAlpha(e.Alpha * (1f - t * t));
            var rect = e.Graphic.rectTransform;
            rect.anchoredPosition = e.Start + e.Drift * t;
            if (e.Collapse)
            {
                rect.anchoredPosition = e.Start - new Vector2(0, rect.rect.height * t / 2f);
                rect.localScale = new Vector3(1f, 1f - t, 1f);
            }
            if (t >= 1f)
            {
                Destroy(e.Graphic.gameObject);
                _effects.RemoveAt(i);
            }
        }

        if (_dipAge < DipTime)
        {
            _dipAge += Time.deltaTime;
            float t = Mathf.Clamp01(_dipAge / DipTime);
            _board.anchoredPosition = _boardHome - new Vector2(0, Mathf.Sin(t * Mathf.PI) * DipDistance);
        }
    }
}
