using UnityEngine;
using UnityEngine.UI;

/// <summary>One drawn square: fill, rim and optional piece letter.</summary>
public class TetrisBlock
{
    private readonly Image _fill;
    private readonly Image _rim;
    private readonly Text _symbol;
    private readonly float _radius;

    public RectTransform Rect => _fill.rectTransform;

    public TetrisBlock(Transform parent, float x, float y, float size, float radius)
    {
        _radius = radius;
        _fill = UiFactory.CreateImage(parent, "Block", ArcadeTheme.Well, radius);
        UiFactory.Place(_fill.rectTransform, x, y, size, size);
        _rim = UiFactory.CreateImage(_fill.transform, "Rim", Color.clear, radius);
        UiFactory.Stretch(_rim.rectTransform);
        _symbol = UiFactory.CreateText(_fill.transform, "", Mathf.RoundToInt(size * 0.6f), ArcadeTheme.Text);
        UiFactory.Stretch(_symbol.rectTransform);
    }

    public bool Visible
    {
        set => _fill.gameObject.SetActive(value);
    }

    public void ShowEmpty()
    {
        _fill.color = ArcadeTheme.Well;
        _rim.enabled = false;
        _symbol.text = "";
    }

    public void ShowPiece(TetrominoType type, bool symbols, float dim = 0f)
    {
        _fill.color = Color.Lerp(TetrisPalette.PieceColor(type), ArcadeTheme.Panel, dim);
        SetRim(Color.Lerp(TetrisPalette.Rim(type), ArcadeTheme.Panel, dim), 4f);
        _symbol.text = symbols ? type.ToString() : "";
    }

    public void ShowGhost(TetrominoType type)
    {
        _fill.color = Color.Lerp(ArcadeTheme.Well, TetrisPalette.PieceColor(type), 0.15f);
        SetRim(TetrisPalette.GhostRim(type), 6f);
        _symbol.text = "";
    }

    private void SetRim(Color color, float thickness)
    {
        _rim.enabled = true;
        _rim.color = color;
        UiFactory.Round(_rim, UiSprites.Ring(thickness / _radius), _radius);
    }
}
