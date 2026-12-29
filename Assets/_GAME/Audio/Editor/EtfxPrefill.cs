using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SignQuest.Audio.Editor
{
    /// <summary>
    /// The Epic Toon FX sounds the fight already played (from AudioSources inside the effect prefabs, now muted),
    /// put onto the matching keys so nothing goes quiet when the game switches to <see cref="Sound"/>.
    /// </summary>
    public static class EtfxPrefill
    {
        public const string Folder = "Assets/Epic Toon FX/Sound/";

        /// <summary>Key → Epic Toon FX file name without the "etfx_" prefix and ".wav".</summary>
        public static readonly IReadOnlyDictionary<string, string> Map = new Dictionary<string, string>
        {
            [SoundKeys.GoblinHurt] = "impact_metal01",
            [SoundKeys.GoblinDie] = "explosion_poof",
            [SoundKeys.GoblinRespawn] = "spawn",
            [SoundKeys.SkillCharge] = "explosion_chargeup",
            [SoundKeys.SkillPerfect] = "explosion_chargeup2",
            [SoundKeys.SkillFizzle] = "explosion_poof",
            [SoundKeys.SkillCast("fire")] = "shoot_fireball2",
            [SoundKeys.SkillImpact("fire")] = "explosion_fireball2",
            [SoundKeys.SkillImpact("meteor")] = "explosion_nuke",
            [SoundKeys.SkillCast("poison")] = "shoot_gas",
            [SoundKeys.SkillImpact("poison")] = "explosion_poisoncloud",
            [SoundKeys.SkillCast("thunder")] = "shoot_lightning",
            [SoundKeys.SkillImpact("thunder")] = "explosion_lightning",
            [SoundKeys.SkillCast("dark")] = "shoot_mystic",
            [SoundKeys.SkillImpact("dark")] = "explosion_soul",
            [SoundKeys.SkillCast("frost")] = "shoot_frost",
            [SoundKeys.SkillImpact("frost")] = "explosion_frost",
            [SoundKeys.CombatStun] = "stun01",
            [SoundKeys.CombatKo] = "explosion_plasma",
            [SoundKeys.CombatLoot] = "explosion_sparkle3",
        };

        public static string PathOf(string file) => Folder + "etfx_" + file + ".wav";

        /// <summary>Fills the keys that have no clip yet; never touches a key the user already set. Returns how many.</summary>
        public static int Fill(SoundLibrary lib)
        {
            int filled = 0;
            foreach (var pair in Map)
            {
                var entry = lib.Find(pair.Key);
                if (entry != null && entry.HasClip) continue;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(PathOf(pair.Value));
                if (clip == null) continue;
                lib.GetOrAdd(pair.Key).Clips.Add(clip);
                filled++;
            }
            if (filled > 0) EditorUtility.SetDirty(lib);
            return filled;
        }
    }
}
