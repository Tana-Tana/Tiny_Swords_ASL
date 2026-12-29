using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The Epic Toon FX prefabs and fonts the sign fight uses, by key ("impact.perfect"…). Lives in Resources so the
/// world scripts find it without scene references; made by Tools > SignQuest > Combat > Build FX Library.
/// </summary>
[CreateAssetMenu(menuName = "SignQuest/Combat FX Library", fileName = "CombatFxLibrary")]
public sealed class CombatFxLibrary : ScriptableObject
{
    public const string ResourcePath = "CombatFxLibrary";

    [Serializable]
    public sealed class Entry
    {
        public string Key;
        public GameObject Prefab;
        [Tooltip("Scale of the effect in the 2D world (ETFX is made for 3D scenes of about 1 unit = 1 m).")]
        public float Scale = 0.5f;
    }

    public List<Entry> Entries = new List<Entry>();
    [Tooltip("Praise text: a round comic font (FX_Bangers SDF, Bangers 2.100 with Vietnamese).")]
    public TMP_FontAsset PraiseFont;
    [Tooltip("Vietnamese text (score line + skill name, hints, boss name): FX_Bangers SDF too.")]
    public TMP_FontAsset BodyFont;

    private static CombatFxLibrary cached;

    public static CombatFxLibrary Load()
    {
        if (cached == null) cached = Resources.Load<CombatFxLibrary>(ResourcePath);
        return cached;
    }

    public Entry Find(string key)
    {
        foreach (var e in Entries)
            if (e != null && e.Key == key)
                return e;
        return null;
    }
}
