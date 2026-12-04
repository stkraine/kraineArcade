using System;
using System.Linq;

/// <summary>The computer player.</summary>
public static class FourOpponent
{
    private const int SmartDepth = 6;
    private const int Win = 100000;

    // Middle columns first: they take part in more lines, and good early guesses speed up the search.
    private static readonly int[] Order = { 3, 2, 4, 1, 5, 0, 6 };

    /// <param name="smart">False for a gentle opponent that often misses things.</param>
    public static int Choose(FourBoard board, bool smart, Random random)
    {
        var open = Order.Where(board.CanDrop).ToArray();
        if (!smart)
        {
            int win = WinningColumn(board, open);
            if (win >= 0) return win;
            // Notices the player's threat only half of the time.
            int threat = Threat(board, open);
            if (threat >= 0 && random.Next(2) == 0) return threat;
            return open[random.Next(open.Length)];
        }

        int best = int.MinValue;
        var choices = new System.Collections.Generic.List<int>();
        foreach (int column in open)
        {
            board.Drop(column);
            // A full window gives every column an exact score, so ties are real ties.
            int score = -Search(board, SmartDepth - 1, -Win * 2, Win * 2);
            board.Undo();
            if (score > best)
            {
                best = score;
                choices.Clear();
            }
            if (score == best) choices.Add(column);
        }
        return choices[random.Next(choices.Count)];
    }

    private static int WinningColumn(FourBoard board, int[] open)
    {
        int player = board.Current;
        foreach (int column in open)
        {
            board.Drop(column);
            bool wins = board.Winner == player;
            board.Undo();
            if (wins) return column;
        }
        return -1;
    }

    // A column where the other player would win if it were their turn.
    private static int Threat(FourBoard board, int[] open)
    {
        foreach (int filler in open)
        {
            board.Drop(filler);
            int reply = -1;
            if (!board.IsOver) reply = WinningColumn(board, Order.Where(board.CanDrop).ToArray());
            board.Undo();
            if (reply >= 0 && reply != filler) return reply;
        }
        return -1;
    }

    // Negamax with alpha-beta pruning; the score is for the player about to move.
    private static int Search(FourBoard board, int depth, int alpha, int beta)
    {
        // The previous move won. Quicker wins and slower losses score better.
        if (board.Winner != 0) return -Win - depth;
        if (board.IsOver) return 0;
        if (depth == 0) return Evaluate(board);

        foreach (int column in Order)
        {
            if (!board.Drop(column)) continue;
            int score = -Search(board, depth - 1, -beta, -alpha);
            board.Undo();
            if (score >= beta) return score;
            if (score > alpha) alpha = score;
        }
        return alpha;
    }

    // Counts lines of four that one player could still complete.
    private static int Evaluate(FourBoard board)
    {
        int total = 0;
        for (int x = 0; x < FourBoard.Columns; x++)
            for (int y = 0; y < FourBoard.Rows; y++)
            {
                total += Window(board, x, y, 1, 0) + Window(board, x, y, 0, 1);
                total += Window(board, x, y, 1, 1) + Window(board, x, y, 1, -1);
            }
        return total;
    }

    private static int Window(FourBoard board, int x, int y, int dx, int dy)
    {
        int endX = x + dx * 3, endY = y + dy * 3;
        if (endX >= FourBoard.Columns || endY >= FourBoard.Rows || endY < 0) return 0;
        int mine = 0, theirs = 0;
        for (int i = 0; i < 4; i++)
        {
            int cell = board.Cell(x + dx * i, y + dy * i);
            if (cell == board.Current) mine++;
            else if (cell != 0) theirs++;
        }
        if (mine > 0 && theirs > 0) return 0;
        int count = mine + theirs;
        int value = count == 3 ? 50 : count == 2 ? 5 : 0;
        return mine > 0 ? value : -value;
    }
}
