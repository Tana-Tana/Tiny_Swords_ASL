using System;
using System.Collections.Generic;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>
    /// What the recognizer listens for on a dialogue line. It runs one model at a time (words, or one letter), so a line
    /// mixing a word hint card (STUCK) with letter answers (A / T) listens for the answers' kind only; with letters,
    /// the first learned answer is the target and a sign seen as another learned answer picks that card.
    /// </summary>
    public static class DialogueTargets
    {
        public static (SignKind kind, IReadOnlyList<string> targets, int[] map) Listen(IReadOnlyList<SignChoiceInfo> choices,
            IReadOnlyList<bool> isHint, Func<string, SignKind> kindOf)
        {
            var kind = AnswerKind(choices, isHint, kindOf);
            var targets = new List<string>();
            var map = new List<int>();
            for (int i = 0; i < choices.Count; i++)
            {
                var c = choices[i];
                if (c == null || !c.Learned || kindOf(c.Glyph) != kind) continue;
                if (kind == SignKind.Letter && targets.Count == 1) break; // one letter at a time
                targets.Add(c.Glyph);
                map.Add(i);
            }
            return (kind, targets, map.ToArray());
        }

        /// <summary>The learned card of <paramref name="kind"/> whose glyph the model saw instead of the target; -1 if none.</summary>
        public static int CardForSeen(IReadOnlyList<SignChoiceInfo> choices, string seen, SignKind kind, Func<string, SignKind> kindOf)
        {
            if (string.IsNullOrWhiteSpace(seen)) return -1;
            for (int i = 0; i < choices.Count; i++)
            {
                var c = choices[i];
                if (c != null && c.Learned && kindOf(c.Glyph) == kind && string.Equals(c.Glyph, seen.Trim(), StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        // The kind of the first answer card that is not a hint card; with only hint cards, theirs.
        private static SignKind AnswerKind(IReadOnlyList<SignChoiceInfo> choices, IReadOnlyList<bool> isHint, Func<string, SignKind> kindOf)
        {
            for (int i = 0; i < choices.Count; i++)
                if (choices[i] != null && !(i < isHint.Count && isHint[i])) return kindOf(choices[i].Glyph);
            return choices.Count > 0 && choices[0] != null ? kindOf(choices[0].Glyph) : SignKind.Word;
        }
    }
}
