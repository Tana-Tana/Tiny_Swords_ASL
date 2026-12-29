using System;
using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.Audio
{
    /// <summary>The clips set for one key. Several clips = one picked at random each time (footsteps, hits).</summary>
    [Serializable]
    public sealed class SoundEntry
    {
        public string Key;
        public List<AudioClip> Clips = new List<AudioClip>();
        [Range(0f, 1f)] public float Volume = 1f;
        [Tooltip("Random pitch change each time it plays (0.05 = ±5%).")]
        [Range(0f, 0.2f)] public float PitchJitter;

        public bool HasClip
        {
            get
            {
                foreach (var c in Clips)
                    if (c != null) return true;
                return false;
            }
        }
    }

    /// <summary>
    /// The game's sounds by key. Lives in Resources so <see cref="Sound"/> finds it without scene references; edit it in
    /// Tools > SignQuest > Sound Board. A key with no entry or no clip is silent.
    /// </summary>
    [CreateAssetMenu(menuName = "SignQuest/Sound Library", fileName = "SoundLibrary")]
    public sealed class SoundLibrary : ScriptableObject
    {
        public const string ResourcePath = "SoundLibrary";

        public List<SoundEntry> Entries = new List<SoundEntry>();
        [Range(0f, 1f)] public float MusicVolume = 0.45f;
        [Range(0f, 1f)] public float SfxVolume = 0.5f;

        private static SoundLibrary cached;

        public static SoundLibrary Load()
        {
            if (cached == null) cached = Resources.Load<SoundLibrary>(ResourcePath);
            return cached;
        }

        internal static void ClearCache() => cached = null;

        public SoundEntry Find(string key)
        {
            foreach (var e in Entries)
                if (e != null && e.Key == key)
                    return e;
            return null;
        }

        public SoundEntry GetOrAdd(string key)
        {
            var e = Find(key);
            if (e != null) return e;
            e = new SoundEntry { Key = key };
            Entries.Add(e);
            return e;
        }
    }
}
