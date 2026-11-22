using System;
using System.Collections.Generic;
using System.Linq;
using SignQuest.UI;

namespace SignQuest.Game.DemoTools
{
    /// <summary>Turns a chain of demo presets into the save data the game starts from.</summary>
    public static class PresetSave
    {
        public const string DefaultLearnedAt = "Nạp sẵn (demo)";

        /// <summary>
        /// <paramref name="start"/> and its parents, oldest first. Stops at a repeated element or past
        /// <paramref name="maxDepth"/> (<paramref name="cyclic"/> = true).
        /// </summary>
        public static List<T> Chain<T>(T start, Func<T, T> parentOf, out bool cyclic, int maxDepth = 32) where T : class
        {
            var chain = new List<T>();
            cyclic = false;
            for (var node = start; node != null; node = parentOf(node))
            {
                if (chain.Contains(node) || chain.Count >= maxDepth)
                {
                    cyclic = true;
                    break;
                }
                chain.Add(node);
            }
            chain.Reverse();
            return chain;
        }

        /// <summary>
        /// One preset from a chain (oldest first): the scalar fields of the last one; flags of all of them; signs in the
        /// order met, a later entry for the same glyph replacing the earlier one in place.
        /// </summary>
        public static PresetData Merge(IReadOnlyList<PresetData> chain)
        {
            var last = chain.LastOrDefault(d => d != null) ?? new PresetData();
            var merged = new PresetData
            {
                Title = last.Title, Level = last.Level, Exp = last.Exp, Coins = last.Coins, Day = last.Day,
                QuestId = last.QuestId, QuestStep = last.QuestStep, RespawnId = last.RespawnId,
                SkipTutorials = last.SkipTutorials, HasPosition = last.HasPosition, Position = last.Position,
                ElevationLevel = last.ElevationLevel,
            };
            var flags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in chain.Where(d => d != null))
            {
                foreach (var f in d.Flags ?? new List<string>())
                    if (!string.IsNullOrWhiteSpace(f) && flags.Add(f)) merged.Flags.Add(f);
                foreach (var s in d.Signs ?? new List<PresetSign>())
                {
                    if (string.IsNullOrWhiteSpace(s?.Glyph)) continue;
                    int at = merged.Signs.FindIndex(m => string.Equals(m.Glyph, s.Glyph, StringComparison.OrdinalIgnoreCase));
                    if (at >= 0) merged.Signs[at] = s;
                    else merged.Signs.Add(s);
                }
            }
            return merged;
        }

        /// <summary>
        /// The save the game loads for <paramref name="d"/>. Signs the catalog cannot use fall back to their
        /// <see cref="PresetSign.Fallback"/>, or are left out with a line in <paramref name="warnings"/>.
        /// </summary>
        public static SaveData ToSaveData(PresetData d, SignCatalog catalog, List<string> warnings)
        {
            int level = Math.Max(1, d.Level);
            var save = new SaveData
            {
                Level = level, Exp = d.Exp, ExpMax = 100 + 50 * (level - 1), Hp = 100, HpMax = 100, Coins = d.Coins, Day = d.Day,
                LastLoginDate = null, QuestId = d.QuestId, QuestStep = d.QuestStep, RespawnId = d.RespawnId,
                Flags = (d.Flags ?? new List<string>()).ToList(),
                CoachSeen = d.SkipTutorials ? Game.TutorialIds.ToList() : new List<string>(),
            };
            foreach (var s in d.Signs ?? new List<PresetSign>())
            {
                string glyph = catalog.Resolve(s.Glyph, s.Fallback);
                if (glyph == null)
                {
                    warnings?.Add($"[Demo] Preset \"{d.Title}\": {s.Glyph} không dùng được (không có trong catalog, bị tắt, hoặc fallback cũng vậy), bỏ qua");
                    continue;
                }
                save.Signs.Add(ToSign(glyph, s, save.Signs.Count + 1));
            }
            return save;
        }

        private static SignSave ToSign(string glyph, PresetSign s, int order)
        {
            string recent = s.Recent ?? "";
            if (recent.Length > SignStats.RecentCount) recent = recent.Substring(recent.Length - SignStats.RecentCount);
            int wrong = recent.Count(c => c == 'x') + s.OlderWrong;
            int attempts = recent.Length + s.OlderCorrect + s.OlderWrong;
            var sign = new SignSave
            {
                Glyph = glyph, Learned = true, LearnedOrder = order,
                LearnedAt = string.IsNullOrWhiteSpace(s.LearnedAt) ? DefaultLearnedAt : s.LearnedAt,
                Attempts = attempts, Correct = recent.Count(c => c == 'o') + s.OlderCorrect,
                LastAttemptDay = attempts > 0 ? s.LastDay : -1, LastScore = attempts > 0 ? s.LastScore : -1,
                Recent = recent.Select(c => (int)(c == 'o' ? AttemptResult.Ok : c == 'x' ? AttemptResult.Wrong : AttemptResult.Uncertain)).ToList(),
            };
            if (!string.IsNullOrWhiteSpace(s.ConfusedWith) && wrong > 0)
            {
                sign.ConfusionKeys.Add(s.ConfusedWith.Trim());
                sign.ConfusionCounts.Add(wrong);
            }
            return sign;
        }
    }
}
