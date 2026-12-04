using UnityEngine;

/// <summary>Saved best score for each game. 0 means there is none yet.</summary>
public static class BestScores
{
    public static string Key(string gameId) => gameId + ".BestScore";

    public static int Get(string gameId) => PlayerPrefs.GetInt(Key(gameId), 0);

    public static bool Beats(int score, int best, bool lowerIsBetter) =>
        score > 0 && (best == 0 || (lowerIsBetter ? score < best : score > best));

    public static void Submit(string gameId, int score, bool lowerIsBetter = false)
    {
        if (!Beats(score, Get(gameId), lowerIsBetter)) return;
        PlayerPrefs.SetInt(Key(gameId), score);
        PlayerPrefs.Save();
    }
}
