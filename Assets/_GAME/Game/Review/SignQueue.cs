using System.Collections.Generic;
using System.Linq;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>
    /// Every rule that picks what the player signs next: plain if/else over the book and the log, no randomness.
    /// Only signs the catalog calls usable are ever picked.
    /// </summary>
    public sealed class SignQueue
    {
        public const string DueReason = "ĐẾN HẠN";
        public const string NewReason = "CHỮ MỚI";
        public const string NewWordReason = "TỪ MỚI";
        public const string ReviewReason = "ÔN LẠI";
        public const string SureLetterReason = "CHỮ ĐÃ CHẮC";
        /// <summary>Below this accuracy a learned sign counts as weak.</summary>
        public const int WeakBelow = 70;

        private readonly PlayerProgress _progress;
        private readonly SignCatalog _catalog;
        private readonly ISignQueueOverride _override;

        public SignQueue(PlayerProgress progress, SignCatalog catalog, ISignQueueOverride overrides = null)
        {
            _progress = progress;
            _catalog = catalog;
            _override = overrides;
        }

        /// <summary>
        /// The sign of the next blow in a fight: forced pick → due for review → weak → the first unlearned sign of
        /// <paramref name="newPool"/> (taught on the spot) → the surest learned sign → none. <paramref name="spotId"/> is
        /// the monster's event id, for a forced pick.
        /// </summary>
        public SignPick PickEncounterSign(SignKind kind, IReadOnlyList<string> newPool, string spotId = null)
        {
            if (TryForced(PickContext.Encounter, spotId, out var forced)) return forced;

            var learned = Learned(kind);
            var due = learned.FirstOrDefault(IsDue);
            if (due != null) return new SignPick(due.Glyph, DueReason);

            var weak = learned.FirstOrDefault(IsWeak);
            if (weak != null) return new SignPick(weak.Glyph, Mastery.WhyReview(weak));

            foreach (var glyph in newPool ?? new string[0])
            {
                if (!_catalog.IsUsable(glyph) || _progress.Contains(glyph)) continue;
                var sign = _catalog.Find(glyph);
                if (sign.Kind == kind) return new SignPick(sign.Glyph, NewReasonFor(kind), isNew: true);
            }

            var sure = Surest(learned);
            return sure != null ? new SignPick(sure.Glyph, ReviewReason) : default;
        }

        /// <summary>
        /// Rương Chữ: the surest letter. Rương Ôn: the <paramref name="rank"/>-th sign needing review (wrapping around
        /// when the book has fewer of them than chests, so 3 chests over HELLO and O give HELLO, O, HELLO).
        /// <paramref name="spotId"/> is the chest's event id, for a forced pick.
        /// </summary>
        public SignPick PickChestSign(ChestMode mode, int rank = 0, string spotId = null)
        {
            if (TryForced(PickContext.Chest, spotId, out var forced)) return forced;
            if (mode == ChestMode.Letter)
            {
                var sure = Surest(Learned(SignKind.Letter));
                return sure != null ? new SignPick(sure.Glyph, SureLetterReason) : default;
            }
            // Candidates: the weak signs; none → the due ones; none → the whole book. Weak first because after a new
            // day every sign is due, and the chests must still bring back what the player got wrong. Ordered by when
            // they were learned, so the three chests of one day keep their signs while one of them gets opened.
            var book = Learned(null);
            var weak = book.Where(IsWeak).ToList();
            var due = book.Where(IsDue).ToList();
            var candidates = (weak.Count > 0 ? weak : due.Count > 0 ? due : book).OrderBy(s => s.LearnedOrder).ToList();
            if (candidates.Count == 0) return default;
            var pick = candidates[((rank % candidates.Count) + candidates.Count) % candidates.Count];
            return new SignPick(pick.Glyph, IsDue(pick) && !IsWeak(pick) ? DueReason : Mastery.WhyReview(pick));
        }

        /// <summary>
        /// A station round of 5 turns: 1 warm-up (the surest sign), 2 weak spots, 2 quick checks (the rest by the
        /// order learned), repeating learned signs when the book is small. Empty with fewer than 2 learned signs.
        /// </summary>
        public List<SignPick> BuildStationPlan()
        {
            var learned = Learned(null);
            var plan = new List<SignPick>();
            if (learned.Count < 2) return plan;

            var warm = Surest(learned);
            plan.Add(new SignPick(warm.Glyph, "Khởi động · ký hiệu Pim chắc tay nhất"));

            var weak = learned.Where(s => s != warm).Take(2).ToList();
            while (weak.Count < 2) weak.Add(weak[0]);
            foreach (var s in weak)
                plan.Add(new SignPick(s.Glyph, IsWeak(s)
                    ? "Ôn điểm yếu · AI chọn vì " + Mastery.WhyReview(s).ToLowerInvariant()
                    : $"Ôn lại · đúng {s.Correct}/{s.Attempts}"));

            var rest = learned.Where(s => s != warm && !weak.Contains(s)).OrderBy(s => s.LearnedOrder).ToList();
            rest.AddRange(learned.OrderBy(s => s.LearnedOrder));
            foreach (var s in rest.Take(2)) plan.Add(new SignPick(s.Glyph, "Kiểm tra nhanh · ẩn video, không gợi ý"));
            return plan;
        }

        /// <summary>"CHỮ MỚI" for a letter, "TỪ MỚI" for a word.</summary>
        public static string NewReasonFor(SignKind kind) => kind == SignKind.Word ? NewWordReason : NewReason;

        /// <summary>
        /// The card label of a set sign (a monster's fixed blow): due → "ĐẾN HẠN", weak → why, not learned → new,
        /// otherwise "ÔN LẠI". Same rules as <see cref="PickEncounterSign"/>.
        /// </summary>
        public string ReasonFor(string glyph)
        {
            var s = _progress.Get(glyph);
            if (s == null || !s.Learned) return NewReasonFor(_catalog.Find(glyph)?.Kind ?? (glyph?.Length == 1 ? SignKind.Letter : SignKind.Word));
            if (IsDue(s)) return DueReason;
            if (IsWeak(s)) return Mastery.WhyReview(s);
            return ReviewReason;
        }

        /// <summary>The next unlearned, usable sign of a lesson set, in order; null when all are learned.</summary>
        public string NextNewSign(IEnumerable<string> lessonSet) =>
            (lessonSet ?? Enumerable.Empty<string>()).FirstOrDefault(g => _catalog.IsUsable(g) && !_progress.Contains(g));

        // ---- rules ----

        /// <summary>Learned, usable signs, weakest first.</summary>
        private List<SignStats> Learned(SignKind? kind) =>
            _progress.Weakest(kind).Where(s => _catalog.IsUsable(s.Glyph)).ToList();

        private bool IsDue(SignStats s) => s.Attempts > 0 && s.LastAttemptDay < _progress.Day;

        private static bool IsWeak(SignStats s) => s.Accuracy < WeakBelow || s.LastMissed;

        private static SignStats Surest(List<SignStats> learned) =>
            learned.OrderByDescending(s => s.Accuracy).ThenByDescending(s => s.Correct).ThenBy(s => s.LearnedOrder)
                .FirstOrDefault();

        /// <summary>A forced sign, labelled by the usual rules ("ĐẾN HẠN", "CHỮ MỚI"…).</summary>
        private bool TryForced(PickContext context, string spotId, out SignPick pick)
        {
            pick = default;
            if (_override == null || !_override.TryNext(context, spotId, out var glyph) || !_catalog.IsUsable(glyph)) return false;
            var found = _catalog.Find(glyph);
            pick = new SignPick(found.Glyph, ReasonFor(found.Glyph), !_progress.Contains(found.Glyph));
            return true;
        }
    }
}
