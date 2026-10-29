using System.Collections.Generic;
using AslRecognition;

namespace SignQuest.UI
{
    /// <summary>Feedback line under the camera after an attempt (rich text).</summary>
    public static class SignFeedback
    {
        public static string For(SignAttempt a)
        {
            switch (a.Result)
            {
                case AttemptResult.Ok:
                    int score = a.Score?.Score ?? 0;
                    string tail = score >= SignScoreTiers.Perfect ? "Hoàn hảo."
                        : score >= SignScoreTiers.Strong ? "Rất chắc tay."
                        : "Thử giữ yên và rõ hơn để được điểm cao hơn.";
                    return "<b>Đúng rồi!</b> " + tail;
                case AttemptResult.Wrong:
                    return $"<b>Chưa đúng.</b> Model thấy <b>{a.Seen}</b>.";
                default:
                    return a.Mode == AslMode.Alphabet
                        ? "Model <b>không chắc</b>. Đưa tay vào giữa khung và giữ yên."
                        : "Model <b>không chắc</b>. Giơ tay, ký rõ rồi hạ tay.";
            }
        }
    }

    /// <summary>
    /// What an attempt or a live update changes in each popup's model; presenters call these from their
    /// <see cref="PopupSignLink"/> callbacks, then refresh the screen.
    /// </summary>
    public static class SignInputApply
    {
        public static void LearnSign(LearnSignGate gate, SignAttempt a) =>
            gate.RecordAttempt(a.Result == AttemptResult.Ok, a.Score?.Score ?? 0, SignFeedback.For(a));

        public static void Practice(PracticeModel m, SignAttempt a) => m.Record(a.Result, a.Seen, SignFeedback.For(a));

        /// <summary>Hold bar and top-1. The second guess is not available (no top-k for letters) and is left alone.</summary>
        public static void PracticeLive(PracticeModel m, SignLive l)
        {
            m.HoldSeconds = l.HoldSeconds;
            if (l.HoldRequired > 0f) m.HoldRequired = l.HoldRequired;
            m.TopGlyph = l.Seen;
            m.CameraFps = l.Fps;
        }

        public static void Encounter(EncounterModel m, SignAttempt a) => m.Score = a.Score;

        public static void EncounterLive(EncounterModel m, SignLive l)
        {
            m.Recognizing = l.HandPresent || l.Signing;
            m.Recognized = l.Seen;
            m.CameraFps = l.Fps;
        }

        /// <summary>The learned choices' glyphs to expect, and for each one its index in <paramref name="choices"/>.
        /// Choices not in the book are left to the keys (they open the lesson).</summary>
        public static (IReadOnlyList<string> targets, int[] map) Choices(IReadOnlyList<SignChoiceInfo> choices)
        {
            var targets = new List<string>();
            var map = new List<int>();
            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i] == null || !choices[i].Learned) continue;
                targets.Add(choices[i].Glyph);
                map.Add(i);
            }
            return (targets, map.ToArray());
        }

        /// <summary>The picked choice's index in the popup, or -1.</summary>
        public static int ChoiceIndex(SignAttempt a, int[] map) =>
            a.Result == AttemptResult.Ok && a.ChoiceIndex >= 0 && a.ChoiceIndex < map.Length ? map[a.ChoiceIndex] : -1;

        /// <summary>Highlights the choice the model leans to, or <paramref name="fallback"/> (the popup's own
        /// highlight) when none; true if it changed.</summary>
        public static bool Highlight(ref int highlighted, int fallback, SignLive l, int[] map)
        {
            int value = l.LeadingChoice >= 0 && l.LeadingChoice < map.Length ? map[l.LeadingChoice] : fallback;
            if (value == highlighted) return false;
            highlighted = value;
            return true;
        }
    }
}
