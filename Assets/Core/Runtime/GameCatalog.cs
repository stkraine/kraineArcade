using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The games in this build. Each game registers itself from its own assembly with
/// <c>[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]</c>.
/// </summary>
public static class GameCatalog
{
    private static readonly List<GameInfo> Games = new List<GameInfo>();
    private static readonly List<string> Errors = new List<string>();

    /// <summary>Sorted by title.</summary>
    public static IReadOnlyList<GameInfo> All => Games;

    /// <summary>Why registrations were refused; empty in a healthy build.</summary>
    public static IReadOnlyList<string> RegistrationErrors => Errors;

    public static void Register(GameInfo game)
    {
        string error = Validate(game);
        if (error != null)
        {
            Errors.Add(error);
            Debug.LogError(error);
            return;
        }
        Games.Add(game);
        Games.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
    }

    private static string Validate(GameInfo game)
    {
        if (string.IsNullOrEmpty(game.Id)) return "A game was registered without an Id.";
        if (string.IsNullOrEmpty(game.Title) || game.DrawArt == null || game.Launch == null)
            return "Game '" + game.Id + "' needs a Title, DrawArt and Launch.";
        if (Games.Exists(g => g.Id == game.Id)) return "Two games use the Id '" + game.Id + "'.";
        return null;
    }

    // Runs before any registration, so entering Play mode without a domain reload starts clean.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Clear()
    {
        Games.Clear();
        Errors.Clear();
    }
}
