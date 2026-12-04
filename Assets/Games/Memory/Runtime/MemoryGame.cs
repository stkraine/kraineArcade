using System;
using System.Linq;

public enum CardState { FaceDown, FaceUp, Matched }

public enum FlipResult { Ignored, First, Match, Mismatch, Won }

/// <summary>The rules of memory matching, with no Unity objects.</summary>
public class MemoryGame
{
    public static readonly int[] PairChoices = { 6, 8, 10 };
    public const int PictureCount = 10;

    private readonly int[] _pictures;
    private readonly CardState[] _states;
    private int _first = -1, _second = -1;

    public int Pairs { get; }
    public int CardCount => _pictures.Length;
    public int Moves { get; private set; }
    public int Found { get; private set; }
    public bool IsWon => Found == Pairs;
    /// <summary>True while two cards that do not match are still showing.</summary>
    public bool HasMismatch => _second >= 0;

    public MemoryGame(int pairs, int? seed = null)
    {
        if (pairs < 1 || pairs > PictureCount) throw new ArgumentOutOfRangeException(nameof(pairs));
        Pairs = pairs;
        var random = seed.HasValue ? new Random(seed.Value) : new Random();
        // A random set of pictures, two of each, in random order.
        var chosen = Enumerable.Range(0, PictureCount).OrderBy(_ => random.Next()).Take(pairs);
        _pictures = chosen.SelectMany(p => new[] { p, p }).OrderBy(_ => random.Next()).ToArray();
        _states = new CardState[_pictures.Length];
    }

    public int Picture(int card) => _pictures[card];
    public CardState State(int card) => _states[card];

    /// <summary>Turns a card face up. A showing mismatch is turned back first.</summary>
    public FlipResult Flip(int card)
    {
        if (_states[card] != CardState.FaceDown) return FlipResult.Ignored;
        HideMismatch();
        _states[card] = CardState.FaceUp;
        if (_first < 0)
        {
            _first = card;
            return FlipResult.First;
        }

        Moves++;
        if (_pictures[card] != _pictures[_first])
        {
            _second = card;
            return FlipResult.Mismatch;
        }
        _states[card] = _states[_first] = CardState.Matched;
        _first = -1;
        Found++;
        return IsWon ? FlipResult.Won : FlipResult.Match;
    }

    public void HideMismatch()
    {
        if (!HasMismatch) return;
        _states[_first] = _states[_second] = CardState.FaceDown;
        _first = _second = -1;
    }
}
