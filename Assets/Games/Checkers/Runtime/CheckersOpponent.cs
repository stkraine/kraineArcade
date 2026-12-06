using System;
using System.Collections.Generic;

/// <summary>The computer player.</summary>
public static class CheckersOpponent
{
    private const int SmartDepth = 6;
    private const int Win = 100000;

    /// <summary>Picks one step; the caller asks again while the same player has to keep jumping.</summary>
    /// <param name="smart">False for a gentle opponent that plays any legal step.</param>
    public static CheckersStep Choose(CheckersBoard board, bool smart, Random random)
    {
        var steps = board.Steps();
        if (!smart) return steps[random.Next(steps.Count)];

        int best = int.MinValue;
        var choices = new List<CheckersStep>();
        foreach (var step in steps)
        {
            int score = Score(board, step, SmartDepth, -Win * 2, Win * 2);
            if (score > best)
            {
                best = score;
                choices.Clear();
            }
            if (score == best) choices.Add(step);
        }
        return choices[random.Next(choices.Count)];
    }

    // The value of a step to the player making it. The same player moves again in the middle of a run of jumps.
    private static int Score(CheckersBoard board, CheckersStep step, int depth, int alpha, int beta)
    {
        var next = board.Clone();
        int player = board.Current;
        next.Play(step);
        return next.Current == player
            ? Search(next, depth - 1, alpha, beta)
            : -Search(next, depth - 1, -beta, -alpha);
    }

    // Alpha-beta; the score is for the player about to move.
    private static int Search(CheckersBoard board, int depth, int alpha, int beta)
    {
        if (board.IsOver) return board.Winner == 0 ? 0 : board.Winner == board.Current ? Win + depth : -Win - depth;
        // Never stop in the middle of a run of jumps.
        if (depth <= 0 && board.ChainFrom < 0) return Evaluate(board);

        foreach (var step in board.Steps())
        {
            int score = Score(board, step, depth, alpha, beta);
            if (score >= beta) return score;
            if (score > alpha) alpha = score;
        }
        return alpha;
    }

    private static int Evaluate(CheckersBoard board)
    {
        int total = 0;
        for (int i = 0; i < CheckersBoard.CellCount; i++)
        {
            int piece = board.Cell(i);
            int owner = CheckersBoard.Owner(piece);
            if (owner == 0) continue;
            int row = i / CheckersBoard.Size, column = i % CheckersBoard.Size;
            int advance = owner == 1 ? CheckersBoard.Size - 1 - row : row;
            int value = CheckersBoard.IsKing(piece) ? 170 : 100 + advance * 4;
            // The middle of the board is stronger than the edges.
            value += (3 - Math.Abs(column * 2 - 7) / 2) * 2;
            total += owner == board.Current ? value : -value;
        }
        return total;
    }
}
