using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>The computer player.</summary>
public static class ReversiOpponent
{
    private const int SmartDepth = 4;
    private const int ExactFrom = 8; // empty cells at which the game is searched to the end
    private const int Finished = 100000;

    // Corners are safe for good; the cells next to them tend to give the corner away.
    private static readonly int[] Weights =
    {
        100, -20, 10,  5,  5, 10, -20, 100,
        -20, -40, -2, -2, -2, -2, -40, -20,
         10,  -2,  5,  1,  1,  5,  -2,  10,
          5,  -2,  1,  0,  0,  1,  -2,   5,
          5,  -2,  1,  0,  0,  1,  -2,   5,
         10,  -2,  5,  1,  1,  5,  -2,  10,
        -20, -40, -2, -2, -2, -2, -40, -20,
        100, -20, 10,  5,  5, 10, -20, 100
    };

    /// <param name="smart">False for a gentle opponent that mostly plays at random.</param>
    public static int Choose(ReversiBoard board, bool smart, Random random)
    {
        var moves = board.Moves().ToArray();
        if (!smart) return moves[random.Next(moves.Length)];

        int empty = board.Count(0);
        int depth = empty <= ExactFrom ? empty : SmartDepth;
        int best = int.MinValue;
        var choices = new List<int>();
        foreach (int move in moves)
        {
            int score = Score(board, move, depth, -Finished * 2, Finished * 2);
            if (score > best)
            {
                best = score;
                choices.Clear();
            }
            if (score == best) choices.Add(move);
        }
        return choices[random.Next(choices.Count)];
    }

    // The value of a move to the player making it. The same player may move again after a pass.
    private static int Score(ReversiBoard board, int move, int depth, int alpha, int beta)
    {
        var next = board.Clone();
        int player = board.Current;
        next.Play(move);
        return next.Current == player
            ? Search(next, depth - 1, alpha, beta)
            : -Search(next, depth - 1, -beta, -alpha);
    }

    // Alpha-beta; the score is for the player about to move.
    private static int Search(ReversiBoard board, int depth, int alpha, int beta)
    {
        int me = board.Current, them = 3 - me;
        if (board.IsOver) return Math.Sign(board.Count(me) - board.Count(them)) * Finished
                                 + board.Count(me) - board.Count(them);
        if (depth <= 0) return Evaluate(board);

        foreach (int move in board.Moves())
        {
            int score = Score(board, move, depth, alpha, beta);
            if (score >= beta) return score;
            if (score > alpha) alpha = score;
        }
        return alpha;
    }

    private static int Evaluate(ReversiBoard board)
    {
        int total = 0;
        for (int i = 0; i < ReversiBoard.CellCount; i++)
        {
            int cell = board.Cell(i);
            if (cell != 0) total += cell == board.Current ? Weights[i] : -Weights[i];
        }
        // Having more places to go matters more than having more discs.
        return total + board.Moves().Count() * 5;
    }
}
