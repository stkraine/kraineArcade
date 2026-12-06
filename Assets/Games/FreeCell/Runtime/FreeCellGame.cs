using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The rules of FreeCell. Cards are numbered 0-51: suit * 13 + rank - 1, with suits spades, hearts,
/// diamonds, clubs. Piles 0-3 are the free cells, 4-7 the foundations and 8-15 the columns; the last card
/// in a pile is the one on top.
/// </summary>
public class FreeCellGame
{
    public const int FirstCell = 0, FirstFoundation = 4, FirstColumn = 8, PileCount = 16;

    private List<int>[] _piles;
    private readonly Stack<List<int>[]> _history = new Stack<List<int>[]>();

    public int Moves { get; private set; }
    public bool CanUndo => _history.Count > 0 && !IsWon;
    public bool IsWon => Enumerable.Range(FirstFoundation, 4).Sum(p => _piles[p].Count) == 52;

    public static int Suit(int card) => card / 13;
    public static int Rank(int card) => card % 13 + 1;
    public static bool IsRed(int card) => Suit(card) == 1 || Suit(card) == 2;

    public FreeCellGame(Random random)
    {
        var deck = Enumerable.Range(0, 52).ToList();
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
        Empty();
        for (int i = 0; i < 52; i++) _piles[FirstColumn + i % 8].Add(deck[i]);
    }

    /// <summary>A given position, for tests.</summary>
    public FreeCellGame(IDictionary<int, int[]> piles)
    {
        Empty();
        foreach (var pile in piles) _piles[pile.Key].AddRange(pile.Value);
    }

    private void Empty() => _piles = Enumerable.Range(0, PileCount).Select(_ => new List<int>()).ToArray();

    public IReadOnlyList<int> Pile(int pile) => _piles[pile];

    private bool Fits(int card, int onto) =>
        IsRed(card) != IsRed(onto) && Rank(card) == Rank(onto) - 1;

    /// <summary>Whether the cards from this one down to the top of its column are a run to move together.</summary>
    private bool IsRun(int pile, int index)
    {
        var cards = _piles[pile];
        for (int i = index; i < cards.Count - 1; i++)
            if (!Fits(cards[i + 1], cards[i])) return false;
        return true;
    }

    /// <summary>Whether this card, with any cards on it, may be picked up.</summary>
    public bool CanLift(int pile, int index)
    {
        if (index < 0 || index >= _piles[pile].Count) return false;
        if (pile < FirstFoundation) return true;
        return pile >= FirstColumn && IsRun(pile, index);
    }

    /// <summary>How many cards may move at once to a column: each free cell and empty column doubles it.</summary>
    public int MaxRun(int target)
    {
        int free = Enumerable.Range(FirstCell, 4).Count(p => _piles[p].Count == 0);
        int empty = Enumerable.Range(FirstColumn, 8).Count(p => _piles[p].Count == 0 && p != target);
        return (free + 1) << empty;
    }

    public bool CanMove(int from, int index, int to)
    {
        if (from == to || !CanLift(from, index) || from >= FirstFoundation && from < FirstColumn) return false;
        int count = _piles[from].Count - index;
        int card = _piles[from][index];
        var target = _piles[to];
        if (to < FirstFoundation) return count == 1 && target.Count == 0;
        if (to < FirstColumn)
        {
            if (count != 1) return false;
            if (target.Count == 0) return Rank(card) == 1;
            int below = target[target.Count - 1];
            return Suit(card) == Suit(below) && Rank(card) == Rank(below) + 1;
        }
        if (count > MaxRun(to)) return false;
        return target.Count == 0 || Fits(card, target[target.Count - 1]);
    }

    public bool Move(int from, int index, int to)
    {
        if (!CanMove(from, index, to)) return false;
        _history.Push(_piles.Select(p => p.ToList()).ToArray());
        var source = _piles[from];
        _piles[to].AddRange(source.GetRange(index, source.Count - index));
        source.RemoveRange(index, source.Count - index);
        Moves++;
        return true;
    }

    /// <summary>The best place for a card: a foundation, then a column, then a free cell; -1 for none.</summary>
    public int BestTarget(int from, int index)
    {
        for (int to = FirstFoundation; to < FirstColumn; to++)
            if (CanMove(from, index, to)) return to;
        for (int to = FirstColumn; to < PileCount; to++)
            if (_piles[to].Count > 0 && CanMove(from, index, to)) return to;
        for (int to = FirstColumn; to < PileCount; to++)
        {
            // Moving a whole column to an empty one achieves nothing.
            bool pointless = from >= FirstColumn && index == 0;
            if (!pointless && _piles[to].Count == 0 && CanMove(from, index, to)) return to;
        }
        for (int to = FirstCell; to < FirstFoundation; to++)
            if (from >= FirstColumn && CanMove(from, index, to)) return to;
        return -1;
    }

    /// <summary>True when the foundations can be filled by moving cards up one at a time.</summary>
    public bool CanFinish
    {
        get
        {
            if (IsWon) return false;
            var copy = new FreeCellGame(Enumerable.Range(0, PileCount).ToDictionary(p => p, p => _piles[p].ToArray()));
            while (copy.PlayOneToFoundation()) { }
            return copy.IsWon;
        }
    }

    /// <summary>Moves one card up to a foundation, from a free cell or a column; used to finish a game.</summary>
    public bool PlayOneToFoundation()
    {
        for (int from = FirstCell; from < PileCount; from++)
        {
            if (from >= FirstFoundation && from < FirstColumn) continue;
            if (_piles[from].Count == 0) continue;
            for (int to = FirstFoundation; to < FirstColumn; to++)
                if (Move(from, _piles[from].Count - 1, to)) return true;
        }
        return false;
    }

    public void Undo()
    {
        if (!CanUndo) return;
        _piles = _history.Pop();
        Moves++;
    }
}
