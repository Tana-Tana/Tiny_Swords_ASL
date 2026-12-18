using System;
using SignQuest.Game;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Wires the world fight layer into whatever scene loads, without touching the content scenes: every goblin
/// MonsterSpot (its name contains "Goblin") gets a <see cref="GoblinBrain"/>, and a scene with monsters gets the
/// <see cref="SignStrikeDirector"/> that shows sign fights. Other monsters keep the popup-only fight.
/// </summary>
public static class CombatBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Scan();
    }

    private static void OnLoaded(Scene scene, LoadSceneMode mode) => Scan();

    public static bool IsGoblin(MonsterSpot spot) =>
        spot != null && spot.name.IndexOf("goblin", StringComparison.OrdinalIgnoreCase) >= 0;

    /// <summary>Adds the goblin brains and the director (safe to call again).</summary>
    public static void Scan()
    {
        var spots = UnityEngine.Object.FindObjectsByType<MonsterSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (spots.Length == 0) return;
        foreach (var spot in spots)
            if (IsGoblin(spot) && spot.GetComponent<GoblinBrain>() == null)
                spot.gameObject.AddComponent<GoblinBrain>();
        SignStrikeDirector.Ensure();
    }
}
