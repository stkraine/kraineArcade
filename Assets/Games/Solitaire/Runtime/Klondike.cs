using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The rules of Klondike. Cards are numbered 0-51: suit * 13 + rank - 1, with suits spades,
/// hearts, diamonds, clubs. Pile 0 is the stock, 1 the waste, 2-5 the foundations and 6-12 the
/// columns. The last card in a pile is the one on top.
/// </summary>
public class Klondike
{
    public const int Stock = 0, Waste = 1, FirstFoundation = 2, FirstColumn = 6, PileCount = 13;

    private List<int>[] _piles;
    private int[] _hidden = new int[PileCount]; // face-down cards at the bottom of each pile
    private readonly Stack<(List<int>[], int[])> _history = new Stack<(List<int>[], int[])>();

    public int DrawCount { get; }
    public int Moves { get; private set; }
    public bool CanUndo => _history.Count > 0 && !IsWon;
    public bool IsWon => Enumerable.Range(FirstFoundation, 4).Sum(p => _piles[p].Count) == 52;
    /// <summary>Nothing is left face down or in the stock, so the rest can play itself.</summary>
    public bool CanFinish => !IsWon && _piles[Stock].Count == 0 && _piles[Waste].Count == 0 && _hidden.All(h => h == 0);

    public static int Suit(int card) => card / 13;
    public static int Rank(int card) => card % 13 + 1;
    public static bool IsRed(int card) => Suit(card) == 1 || Suit(card) == 2;

    public Klondike(Random random, int drawCount = 1)
    {
        DrawCount = drawCount;
        var deck = Enumerable.Range(0, 52).ToList();
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
        Empty();
        int next = 0;
        for (int c = 0; c < 7; c++)
        {
            for (int i = 0; i <= c; i++) _piles[FirstColumn + c].Add(deck[next++]);
            _hidden[FirstColumn + c] = c;
        }
        _piles[Stock].AddRange(deck.Skip(next));
        _hidden[Stock] = _piles[Stock].Count;
    }

    /// <summary>A given position, for tests; missing piles are empty and all but the stock face up.</summary>
    public Klondike(IDictionary<int, int[]> piles)
    {
        DrawCount = 1;
        Empty();
        foreach (var pile in piles) _piles[pile.Key].AddRange(pile.Value);
        _hidden[Stock] = _piles[Stock].Count;
    }

    private void Empty() => _piles = Enumerable.Range(0, PileCount).Select(_ => new List<int>()).ToArray();

    public IReadOnlyList<int> Pile(int pile) => _piles[pile];
    public bool IsFaceUp(int pile, int index) => index >= _hidden[pile];

    /// <summary>Whether this card, with any cards on it, may be picked up.</summary>
    public bool CanLift(int pile, int index)
    {
        if (pile == Stock || index < 0 || index >= _piles[pile].Count || !IsFaceUp(pile, index)) return false;
        return pile >= FirstColumn || index == _piles[pile].Count - 1;
    }

    public bool CanMove(int from, int index, int to)
    {
        if (from == to || !CanLift(from, index) || to < FirstFoundation) return false;
        int card = _piles[from][index];
        var target = _piles[to];
        if (to < FirstColumn)
        {
            if (index != _piles[from].Count - 1) return false;
            if (target.Count == 0) return Rank(card) == 1;
            int below = target[target.Count - 1];
            return Suit(card) == Suit(below) && Rank(card) == Rank(below) + 1;
        }
        if (target.Count == 0) return Rank(card) == 13;
        int top = target[target.Count - 1];
        return IsRed(card) != IsRed(top) && Rank(card) == Rank(top) - 1;
    }

    public bool Move(int from, int index, int to)
    {
        if (!CanMove(from, index, to)) return false;
        Remember();
        var source = _piles[from];
        _piles[to].AddRange(source.GetRange(index, source.Count - index));
        source.RemoveRange(index, source.Count - index);
        // Turn up the card that was underneath.
        if (source.Count > 0 && _hidden[from] >= source.Count) _hidden[from] = source.Count - 1;
        return true;
    }

    /// <summary>The best place for a card: a foundation if possible, else a column; -1 for none.</summary>
    public int BestTarget(int from, int index)
    {
        for (int to = FirstFoundation; to < PileCount; to++)
        {
            // Moving a king from one empty space to another achieves nothing.
            bool pointless = from >= FirstColumn && to >= FirstColumn && index == 0 && _piles[to].Count == 0;
            if (!pointless && CanMove(from, index, to)) return to;
        }
        return -1;
    }

    /// <summary>Turns cards from the stock, or gathers the waste back when the stock is empty.</summary>
    public bool Draw()
    {
        var stock = _piles[Stock];
        var waste = _piles[Waste];
        if (stock.Count == 0 && waste.Count == 0) return false;
        Remember();
        if (stock.Count == 0)
        {
            for (int i = waste.Count - 1; i >= 0; i--) stock.Add(waste[i]);
            waste.Clear();
        }
        else
        {
            for (int i = 0; i < DrawCount && stock.Count > 0; i++)
            {
                waste.Add(stock[stock.Count - 1]);
                stock.RemoveAt(stock.Count - 1);
            }
        }
        _hidden[Stock] = stock.Count;
        return true;
    }

    /// <summary>Moves one card to a foundation; used to finish a won position.</summary>
    public bool PlayOneToFoundation()
    {
        for (int from = FirstColumn; from < PileCount; from++)
            for (int to = FirstFoundation; to < FirstColumn; to++)
                if (Move(from, _piles[from].Count - 1, to)) return true;
        return false;
    }

    private void Remember()
    {
        _history.Push((_piles.Select(p => p.ToList()).ToArray(), (int[])_hidden.Clone()));
        Moves++;
    }

    public void Undo()
    {
        if (!CanUndo) return;
        (_piles, _hidden) = _history.Pop();
        Moves++;
    }
}
