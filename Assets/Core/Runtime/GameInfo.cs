using System;
using UnityEngine;

public enum GameCategory { Arcade, Puzzle, Board, Cards }

/// <summary>Everything the arcade needs to know to list and start a game.</summary>
public class GameInfo
{
    /// <summary>Unique and permanent: saved scores are keyed by it.</summary>
    public string Id;
    public string Title;
    public GameCategory Category;
    /// <summary>True when a smaller score is better, such as moves taken.</summary>
    public bool LowerScoreIsBetter;
    /// <summary>Optional home-screen text for a best score; 0 means none yet. Default "Best  N".</summary>
    public Func<int, string> BestLabel;
    /// <summary>Draws the home-screen artwork into a 400x280 area.</summary>
    public Action<RectTransform> DrawArt;
    /// <summary>Starts the game, usually by adding its controller to the given object.</summary>
    public Action<GameObject> Launch;
}
