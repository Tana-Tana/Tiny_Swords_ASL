using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Demo
{
    /// <summary>
    /// The player's progress in the demo, kept in memory: the Sign Book with per-sign statistics, coins, EXP, level
    /// and HP. Every attempt is also appended to a JSON-lines learning log (one line per attempt) that the review
    /// picks and the Sign Book read from.
    /// </summary>
    public sealed class DemoProgress : ISignBook
    {
        public sealed class SignStats
        {
            public SignKind Kind;
            public string Glyph;
            public bool Learned;
            public int LearnedOrder;
            public string LearnedAt;
            public int Attempts;
            public int Correct;
            public int LastScore = -1;
            public readonly List<AttemptResult> Recent = new List<AttemptResult>();
            /// <summary>What the model saw instead of this sign, and how often.</summary>
            public readonly Dictionary<string, int> Confusions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            /// <summary>Percent correct; -1 before the first attempt.</summary>
            public int Accuracy => Attempts > 0 ? Mathf.RoundToInt(100f * Correct / Attempts) : -1;

            public KeyValuePair<string, int> TopConfusion =>
                Confusions.OrderByDescending(c => c.Value).FirstOrDefault();
        }

        public const int RecentCount = 10;

        private readonly Dictionary<string, SignStats> _signs = new Dictionary<string, SignStats>(StringComparer.OrdinalIgnoreCase);
        private int _learnedCount;

        public int Level = 1;
        public int Exp;
        public int ExpMax = 100;
        public int Hp = 100;
        public int HpMax = 100;
        public int Coins;
        /// <summary>Where the player is ("Bà Vú", "Trạm Luyện Tập"): stamped on learned signs and log lines.</summary>
        public string Place = "Làng Khởi Đầu";

        public string LogPath { get; }

        public DemoProgress(string logPath)
        {
            LogPath = logPath;
        }

        public IEnumerable<SignStats> LearnedSigns => _signs.Values.Where(s => s.Learned).OrderBy(s => s.LearnedOrder);

        public SignStats Get(string glyph) => !string.IsNullOrEmpty(glyph) && _signs.TryGetValue(glyph, out var s) ? s : null;

        // ---- ISignBook ----

        public bool Contains(string glyph) => Get(glyph)?.Learned ?? false;

        public void Add(string glyph)
        {
            var s = Stats(glyph);
            if (s.Learned) return;
            s.Learned = true;
            s.LearnedOrder = ++_learnedCount;
            s.LearnedAt = Place;
            Log("learned", glyph, s.Kind, null);
        }

        // ---- attempts ----

        /// <summary>Records one attempt at <paramref name="target"/>.</summary>
        public void Record(string target, SignAttempt a)
        {
            if (string.IsNullOrEmpty(target) || a == null) return;
            var s = Stats(target);
            s.Attempts++;
            if (a.Result == AttemptResult.Ok) s.Correct++;
            else if (a.Result == AttemptResult.Wrong && !string.IsNullOrEmpty(a.Seen) && a.Seen != "?" &&
                     !string.Equals(a.Seen, target, StringComparison.OrdinalIgnoreCase))
            {
                s.Confusions.TryGetValue(a.Seen, out int n);
                s.Confusions[a.Seen] = n + 1;
            }
            s.LastScore = a.Score?.Score ?? 0;
            s.Recent.Add(a.Result);
            while (s.Recent.Count > RecentCount) s.Recent.RemoveAt(0);
            Log("attempt", target, s.Kind, a);
        }

        /// <summary>The player said the model got it wrong: kept in the log for retraining.</summary>
        public void ReportModelWrong(string target, string seen)
        {
            var s = Stats(target);
            Log("report", target, s.Kind, new SignAttempt { Result = AttemptResult.Uncertain, Seen = seen });
        }

        // ---- review picks: plain rules over the log ----

        /// <summary>
        /// Learned signs, weakest first: lowest accuracy, then the most recent miss, then the fewest attempts.
        /// Signs never tried count as weak (accuracy unknown).
        /// </summary>
        public List<SignStats> Weakest(SignKind? kind = null) =>
            LearnedSigns.Where(s => kind == null || s.Kind == kind)
                .OrderBy(s => s.Accuracy < 0 ? 50 : s.Accuracy)
                .ThenByDescending(s => s.Recent.Count > 0 && s.Recent[s.Recent.Count - 1] != AttemptResult.Ok)
                .ThenBy(s => s.Attempts)
                .ToList();

        /// <summary>Why <paramref name="s"/> was picked for review, for the sign card and the station subtitle.</summary>
        public static string WhyReview(SignStats s)
        {
            if (s.Attempts == 0) return "CHƯA LUYỆN LẦN NÀO";
            var top = s.TopConfusion;
            if (top.Value > 0) return $"HAY NHẦM {top.Key} · đúng {s.Correct}/{s.Attempts}";
            return $"ÔN ĐIỂM YẾU · đúng {s.Correct}/{s.Attempts}";
        }

        // ---- mastery (GDD 10.4, simplified for the demo) ----

        private static readonly (SignMedal medal, int correct, int accuracy)[] MedalSteps =
        {
            (SignMedal.Bronze, 5, 60), (SignMedal.Silver, 15, 75), (SignMedal.Gold, 30, 85), (SignMedal.Diamond, 60, 90),
        };

        public static SignMedal Medal(SignStats s)
        {
            if (s == null || !s.Learned) return SignMedal.None;
            var medal = SignMedal.New;
            foreach (var step in MedalSteps)
                if (s.Correct >= step.correct && s.Accuracy >= step.accuracy) medal = step.medal;
            return medal;
        }

        /// <summary>Correct count and accuracy needed for the next medal.</summary>
        public static (int correct, int accuracy) NextMedalNeeds(SignStats s)
        {
            var medal = Medal(s);
            foreach (var step in MedalSteps)
                if (step.medal > medal) return (step.correct, step.accuracy);
            return (MedalSteps[MedalSteps.Length - 1].correct, MedalSteps[MedalSteps.Length - 1].accuracy);
        }

        /// <summary>"HAY SAI" / "NHẦM C" when the sign needs review, else empty.</summary>
        public static string ReviewTag(SignStats s)
        {
            if (s == null || !s.Learned || s.Attempts < 2 || s.Accuracy >= 70) return "";
            var top = s.TopConfusion;
            return top.Value > 0 ? "NHẦM " + top.Key : "HAY SAI";
        }

        // ---- rewards ----

        /// <summary>Adds EXP (levelling up past <see cref="ExpMax"/>) and coins; true on a level-up.</summary>
        public bool Reward(int exp, int coins)
        {
            Coins += coins;
            Exp += exp;
            bool levelled = false;
            while (Exp >= ExpMax)
            {
                Exp -= ExpMax;
                Level++;
                ExpMax += 50;
                Hp = HpMax;
                levelled = true;
            }
            return levelled;
        }

        // ---- internals ----

        private SignStats Stats(string glyph)
        {
            if (_signs.TryGetValue(glyph, out var s)) return s;
            var info = DemoSigns.Find(glyph);
            s = new SignStats
            {
                Glyph = info?.Glyph ?? glyph,
                Kind = info?.Kind ?? (glyph.Length == 1 ? SignKind.Letter : SignKind.Word),
            };
            _signs[glyph] = s;
            return s;
        }

        private void Log(string type, string target, SignKind kind, SignAttempt a)
        {
            if (string.IsNullOrEmpty(LogPath)) return;
            var sb = new StringBuilder("{");
            Field(sb, "time", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture));
            Field(sb, "type", type);
            Field(sb, "place", Place);
            Field(sb, "target", target);
            Field(sb, "kind", kind == SignKind.Letter ? "letter" : "word");
            if (a != null)
            {
                Field(sb, "result", a.Result.ToString().ToLowerInvariant());
                Field(sb, "seen", a.Seen ?? "");
                if (a.Score != null)
                {
                    Number(sb, "score", a.Score.Score);
                    Number(sb, "confidence", a.Score.Confidence);
                    Number(sb, "stability", a.Score.Stability);
                    Number(sb, "speed", a.Score.Speed);
                }
            }
            sb.Length--; // trailing comma
            sb.Append('}');
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                File.AppendAllText(LogPath, sb + "\n");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Demo] Could not write the learning log: " + e.Message);
            }
        }

        private static void Field(StringBuilder sb, string key, string value)
        {
            sb.Append('"').Append(key).Append("\":\"");
            foreach (char c in value ?? "")
            {
                if (c == '"' || c == '\\') sb.Append('\\');
                if (c < ' ') continue;
                sb.Append(c);
            }
            sb.Append("\",");
        }

        private static void Number(StringBuilder sb, string key, float value) =>
            sb.Append('"').Append(key).Append("\":").Append(value.ToString("0.###", CultureInfo.InvariantCulture)).Append(',');
    }
}
