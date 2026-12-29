using System;
using System.Collections.Generic;
using AslRecognition;

namespace SignQuest.UI
{
    /// <summary>Which expected signs the model can check, spelled as its labels.</summary>
    public static class SignTargets
    {
        /// <summary>Model labels that are never something to sign.</summary>
        private static readonly string[] NotSigns = { "NONE", "nothing", "del", "space" };

        /// <summary>
        /// Trims the targets and keeps those the model knows, spelled like its labels (matched ignoring case); the
        /// others go to <paramref name="rejected"/>. Without labels yet (no server hello) every trimmed target is kept.
        /// <paramref name="keptIndices"/> receives, for each kept target, its index in <paramref name="targets"/>.
        /// </summary>
        public static IReadOnlyList<string> Filter(SignKind kind, IReadOnlyList<string> targets,
            IReadOnlyList<string> modelLabels, ICollection<string> rejected, List<int> keptIndices = null)
        {
            var kept = new List<string>();
            keptIndices?.Clear();
            if (targets == null) return kept;
            for (int i = 0; i < targets.Count; i++)
            {
                string target = targets[i]?.Trim();
                if (string.IsNullOrEmpty(target)) continue;
                if (Array.Exists(NotSigns, s => Same(s, target)))
                {
                    rejected?.Add(target);
                    continue;
                }
                string label = modelLabels == null ? target : Find(modelLabels, target);
                if (label == null)
                {
                    rejected?.Add(target);
                    continue;
                }
                kept.Add(label);
                keptIndices?.Add(i);
            }
            return kept;
        }

        /// <summary>An index in the kept list back to the requested list; -1 when out of range.</summary>
        public static int ToRequestedIndex(int keptIndex, IReadOnlyList<int> keptIndices) =>
            keptIndex >= 0 && keptIndices != null && keptIndex < keptIndices.Count ? keptIndices[keptIndex] : -1;

        private static string Find(IReadOnlyList<string> labels, string target)
        {
            foreach (var label in labels)
                if (Same(label, target)) return label;
            return null;
        }

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>When the recognizer runs and in which mode (plan decisions Q3, Q5).</summary>
    public static class SignInputDemand
    {
        /// <summary>Frames are sent (and the webcam is on) only while a popup expects a sign or the HUD camera shows.</summary>
        public static bool ShouldRun(bool hasOwner, bool freeRecognition) => hasOwner || freeRecognition;

        /// <summary>The expected sign's kind; free recognition (HUD) is words only.</summary>
        public static AslMode ModeFor(bool hasOwner, SignKind kind) =>
            hasOwner && kind == SignKind.Letter ? AslMode.Alphabet : AslMode.Words;
    }
}
