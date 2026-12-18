using System;
using System.Collections.Generic;
using System.Linq;

using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>
    /// Everything the player has done: the Sign Book with per-sign statistics, level, EXP, HP, coins, quest position
    /// and world flags. Kept in memory; <see cref="SaveService"/> writes it at a shrine and
    /// <see cref="LearningLog"/> writes every attempt as it happens.
    /// </summary>
    public sealed class PlayerProgress : ISignBook
    {
        private readonly SignCatalog _catalog;
        private readonly Dictionary<string, SignStats> _signs = new Dictionary<string, SignStats>(StringComparer.OrdinalIgnoreCase);
        private int _learnedCount;

        public int Level = 1;
        public int Exp;
        public int ExpMax = 100;
        public int Hp = 100;
        public int HpMax = 100;
        public int Coins;
        /// <summary>Play day: review picks call a sign "due" once a day has passed since its last attempt.</summary>
        public int Day;
        /// <summary>Calendar date of the last launch (yyyy-MM-dd), for <see cref="DayClock"/>.</summary>
        public string LastLoginDate;
        public string QuestId;
        public int QuestStep;
        public string RespawnId;
        public readonly HashSet<string> Flags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>First-time tutorials already shown.</summary>
        public readonly HashSet<string> CoachSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Where the player is ("Bà Vú", "Trạm Luyện Tập"): stamped on learned signs and log lines.</summary>
        public string Place = "Làng Khởi Đầu";

        /// <summary>A sign went into the book.</summary>
        public event Action<string, SignStats> Learned;
        /// <summary>One attempt was recorded (target, attempt).</summary>
        public event Action<string, SignAttempt> Recorded;

        public PlayerProgress(SignCatalog catalog)
        {
            _catalog = catalog ?? new SignCatalog(null);
        }

        public IEnumerable<SignStats> LearnedSigns => _signs.Values.Where(s => s.Learned).OrderBy(s => s.LearnedOrder);

        public SignStats Get(string glyph) =>
            !string.IsNullOrWhiteSpace(glyph) && _signs.TryGetValue(glyph.Trim(), out var s) ? s : null;

        // ---- ISignBook ----

        public bool Contains(string glyph) => Get(glyph)?.Learned ?? false;

        public void Add(string glyph)
        {
            if (string.IsNullOrWhiteSpace(glyph)) return;
            var s = Stats(glyph);
            if (s.Learned) return;
            s.Learned = true;
            s.LearnedOrder = ++_learnedCount;
            s.LearnedAt = Place;
            Learned?.Invoke(s.Glyph, s);
        }

        // ---- attempts ----

        /// <summary>Records one attempt at <paramref name="target"/>.</summary>
        public void Record(string target, SignAttempt a)
        {
            if (string.IsNullOrWhiteSpace(target) || a == null) return;
            var s = Stats(target);
            s.Attempts++;
            if (a.Result == AttemptResult.Ok) s.Correct++;
            else if (a.Result == AttemptResult.Wrong && !string.IsNullOrEmpty(a.Seen) && a.Seen != "?" &&
                     !string.Equals(a.Seen, s.Glyph, StringComparison.OrdinalIgnoreCase))
            {
                s.Confusions.TryGetValue(a.Seen, out int n);
                s.Confusions[a.Seen] = n + 1;
            }
            s.LastScore = a.Score?.Score ?? 0;
            s.LastAttemptDay = Day;
            s.Recent.Add(a.Result);
            while (s.Recent.Count > SignStats.RecentCount) s.Recent.RemoveAt(0);
            Recorded?.Invoke(s.Glyph, a);
        }

        /// <summary>
        /// Learned signs, weakest first: lowest accuracy (never tried counts as 50), then the most recent miss, then
        /// the fewest attempts, then the order learned.
        /// </summary>
        public List<SignStats> Weakest(SignKind? kind = null) =>
            LearnedSigns.Where(s => kind == null || s.Kind == kind)
                .OrderBy(s => s.Accuracy < 0 ? 50 : s.Accuracy)
                .ThenByDescending(s => s.LastMissed)
                .ThenBy(s => s.Attempts)
                .ThenBy(s => s.LearnedOrder)
                .ToList();

        /// <summary>A new play day ("new login"): review chests refill, learned signs not tried today become due.</summary>
        public void NewDay() => Day++;

        // ---- rewards ----

        /// <summary>The numbers the HUD shows (and the reward count-up runs between).</summary>
        public RewardStats Stats() => new RewardStats(Level, Exp, ExpMax, Coins);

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

        // ---- save ----

        public SaveData ToSave()
        {
            var data = new SaveData
            {
                Level = Level, Exp = Exp, ExpMax = ExpMax, Hp = Hp, HpMax = HpMax, Coins = Coins, Day = Day, LastLoginDate = LastLoginDate,
                QuestId = QuestId, QuestStep = QuestStep, RespawnId = RespawnId,
                Flags = Flags.ToList(), CoachSeen = CoachSeen.ToList(),
            };
            foreach (var s in _signs.Values)
            {
                data.Signs.Add(new SignSave
                {
                    Glyph = s.Glyph, Learned = s.Learned, LearnedOrder = s.LearnedOrder, LearnedAt = s.LearnedAt,
                    Attempts = s.Attempts, Correct = s.Correct, LastScore = s.LastScore, LastAttemptDay = s.LastAttemptDay,
                    Recent = s.Recent.Select(r => (int)r).ToList(),
                    ConfusionKeys = s.Confusions.Keys.ToList(), ConfusionCounts = s.Confusions.Values.ToList(),
                });
            }
            return data;
        }

        /// <summary>Signs no longer in the catalog stay in the book (their stats are not lost); picks skip them.</summary>
        public static PlayerProgress FromSave(SaveData data, SignCatalog catalog)
        {
            var p = new PlayerProgress(catalog);
            if (data == null) return p;
            p.Level = data.Level;
            p.Exp = data.Exp;
            p.ExpMax = data.ExpMax;
            p.Hp = data.Hp;
            p.HpMax = data.HpMax;
            p.Coins = data.Coins;
            p.Day = data.Day;
            p.LastLoginDate = data.LastLoginDate;
            p.QuestId = data.QuestId;
            p.QuestStep = Math.Max(0, data.QuestStep);
            p.RespawnId = data.RespawnId;
            foreach (var f in data.Flags ?? new List<string>()) p.Flags.Add(UpgradeFlag(f));
            foreach (var c in data.CoachSeen ?? new List<string>()) p.CoachSeen.Add(c);
            foreach (var save in data.Signs ?? new List<SignSave>())
            {
                if (string.IsNullOrWhiteSpace(save?.Glyph)) continue;
                var s = p.Stats(save.Glyph);
                s.Learned = save.Learned;
                s.LearnedOrder = save.LearnedOrder;
                s.LearnedAt = save.LearnedAt;
                s.Attempts = save.Attempts;
                s.Correct = save.Correct;
                s.LastScore = save.LastScore;
                s.LastAttemptDay = save.LastAttemptDay;
                foreach (int r in save.Recent ?? new List<int>()) s.Recent.Add((AttemptResult)r);
                var keys = save.ConfusionKeys ?? new List<string>();
                var counts = save.ConfusionCounts ?? new List<int>();
                for (int i = 0; i < keys.Count && i < counts.Count; i++) s.Confusions[keys[i]] = counts[i];
                p._learnedCount = Math.Max(p._learnedCount, s.LearnedOrder);
            }
            return p;
        }

        /// <summary>Saves from plan 1 named done flags "chest:{event}" and "defeated:{event}"; now they are "done:{event}".</summary>
        private static string UpgradeFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return flag;
            if (flag.StartsWith("chest:", StringComparison.OrdinalIgnoreCase)) return "done:" + flag.Substring("chest:".Length);
            if (flag.StartsWith("defeated:", StringComparison.OrdinalIgnoreCase)) return "done:" + flag.Substring("defeated:".Length);
            return flag;
        }

        private SignStats Stats(string glyph)
        {
            glyph = glyph.Trim();
            if (_signs.TryGetValue(glyph, out var s)) return s;
            var info = _catalog.Find(glyph);
            s = new SignStats
            {
                Glyph = info?.Glyph ?? glyph,
                Kind = info?.Kind ?? (glyph.Length == 1 ? SignKind.Letter : SignKind.Word),
            };
            _signs[glyph] = s;
            return s;
        }
    }
}
