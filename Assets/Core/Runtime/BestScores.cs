using UnityEngine;

/// <summary>Saved best score for each game.</summary>
public static class BestScores
{
    public static string Key(string gameId) => gameId + ".BestScore";

    public static int Get(string gameId) => PlayerPrefs.GetInt(Key(gameId), 0);

    public static void Submit(string gameId, int score)
    {
        if (score <= Get(gameId)) return;
        PlayerPrefs.SetInt(Key(gameId), score);
        PlayerPrefs.Save();
    }
}
