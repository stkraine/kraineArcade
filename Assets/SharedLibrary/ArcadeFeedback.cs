using System;
using UnityEngine;

/// <summary>Moments that deserve a response. Sound and haptics can subscribe to these.</summary>
public enum UiCue { Press, Lock, HardDrop, LineClear, LevelUp, GameOver, NewBest }

public static class ArcadeFeedback
{
    private const string ReduceMotionKey = "Arcade.ReduceMotion";

    public static event Action<UiCue> Cue;

    public static void Play(UiCue cue) => Cue?.Invoke(cue);

    /// <summary>When true, movement effects (scaling, shaking, sliding) are skipped.</summary>
    public static bool ReduceMotion
    {
        get => PlayerPrefs.GetInt(ReduceMotionKey, 0) == 1;
        set => PlayerPrefs.SetInt(ReduceMotionKey, value ? 1 : 0);
    }
}
