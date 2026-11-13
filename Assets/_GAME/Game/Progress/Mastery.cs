using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>Medals and review labels of a sign (GDD 10.4, simplified).</summary>
    public static class Mastery
    {
        private static readonly (SignMedal medal, int correct, int accuracy)[] Steps =
        {
            (SignMedal.Bronze, 5, 60), (SignMedal.Silver, 15, 75), (SignMedal.Gold, 30, 85), (SignMedal.Diamond, 60, 90),
        };

        public static SignMedal Medal(SignStats s)
        {
            if (s == null || !s.Learned) return SignMedal.None;
            var medal = SignMedal.New;
            foreach (var step in Steps)
                if (s.Correct >= step.correct && s.Accuracy >= step.accuracy) medal = step.medal;
            return medal;
        }

        /// <summary>Correct count and accuracy needed for the next medal.</summary>
        public static (int correct, int accuracy) NextMedalNeeds(SignStats s)
        {
            var medal = Medal(s);
            foreach (var step in Steps)
                if (step.medal > medal) return (step.correct, step.accuracy);
            var last = Steps[Steps.Length - 1];
            return (last.correct, last.accuracy);
        }

        /// <summary>"HAY SAI" / "NHẦM C" when the sign needs review, else empty.</summary>
        public static string ReviewTag(SignStats s)
        {
            if (s == null || !s.Learned || s.Attempts < 2 || s.Accuracy >= 70) return "";
            var top = s.TopConfusion;
            return top.Value > 0 ? "NHẦM " + top.Key : "HAY SAI";
        }

        /// <summary>Why <paramref name="s"/> was picked for review, for the sign card and the station subtitle.</summary>
        public static string WhyReview(SignStats s)
        {
            if (s.Attempts == 0) return "CHƯA LUYỆN LẦN NÀO";
            var top = s.TopConfusion;
            if (top.Value > 0) return $"HAY NHẦM {top.Key} · đúng {s.Correct}/{s.Attempts}";
            return $"ÔN ĐIỂM YẾU · đúng {s.Correct}/{s.Attempts}";
        }
    }
}
