using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

namespace SignQuest.UI
{
    /// <summary>
    /// Sample video of every sign, keyed by glyph ("A", "THANK-YOU", "Nothing") the same way as the Sign Book and the
    /// recognizer labels: case does not matter. Built by "Tools/SignQuest/UI/Build Sign Video Library" from
    /// Assets/_GAME/Signs/Videos/{Letters,Words}.
    /// </summary>
    [CreateAssetMenu(menuName = "SignQuest/Sign Video Library", fileName = "SignVideoLibrary")]
    public sealed class SignVideoLibrary : ScriptableObject
    {
        public const string AssetPath = "Assets/_GAME/Signs/SignVideoLibrary.asset";

        [Serializable]
        public sealed class Entry
        {
            public string Glyph;
            public SignKind Kind;
            public VideoClip Clip;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        private Dictionary<string, Entry> _byGlyph;

        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>Replaces every entry; a glyph given twice keeps the last one.</summary>
        public void SetEntries(IEnumerable<Entry> value)
        {
            var byGlyph = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();
            foreach (var entry in value)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.Glyph)) continue;
                string key = entry.Glyph.Trim();
                if (!byGlyph.ContainsKey(key)) order.Add(key);
                byGlyph[key] = entry;
            }
            entries = order.ConvertAll(key => byGlyph[key]);
            _byGlyph = null;
        }

        /// <summary>The entry of a glyph, or null when there is none.</summary>
        public Entry Find(string glyph)
        {
            if (string.IsNullOrWhiteSpace(glyph)) return null;
            if (_byGlyph == null)
            {
                _byGlyph = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in entries)
                    if (entry != null && !string.IsNullOrWhiteSpace(entry.Glyph)) _byGlyph[entry.Glyph.Trim()] = entry;
            }
            return _byGlyph.TryGetValue(glyph.Trim(), out var found) ? found : null;
        }

        /// <summary>Sets the lesson's sample video; null when this sign has none.</summary>
        public void Fill(SignLessonInfo lesson)
        {
            if (lesson == null) return;
            lesson.Video = Find(lesson.Glyph)?.Clip;
        }

        // The lookup is rebuilt after the asset is (re)loaded or edited in the Inspector.
        private void OnEnable() => _byGlyph = null;

        private void OnValidate() => _byGlyph = null;
    }
}
