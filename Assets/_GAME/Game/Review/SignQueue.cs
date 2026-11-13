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
        /// <paramref name="newPool"/> (taught on the spot) → the surest learned sign → none.
        /// </summary>
        public SignPick PickEncounterSign(SignKind kind, IReadOnlyList<string> newPool)
        {
            if (TryForced(PickContext.Encounter, out var forced)) return forced;

            var learned = Learned(kind);
            var due = learned.FirstOrDefault(IsDue);
            if (due != null) return new SignPick(due.Glyph, DueReason);

            var weak = learned.FirstOrDefault(IsWeak);
            if (weak != null) return new SignPick(weak.Glyph, Mastery.WhyReview(weak));

            foreach (var glyph in newPool ?? new string[0])
            {
                if (!_catalog.IsUsable(glyph) || _progress.Contains(glyph)) continue;
                var sign = _catalog.Find(glyph);
                if (sign.Kind == kind) return new SignPick(sign.Glyph, NewReason, isNew: true);
            }

            var sure = Surest(learned);
            return sure != null ? new SignPick(sure.Glyph, ReviewReason) : default;
        }

        public SignPick PickChestSign(ChestMode mode)
        {
            if (TryForced(PickContext.Chest, out var forced)) return forced;
            if (mode == ChestMode.Letter)
            {
                var sure = Surest(Learned(SignKind.Letter));
                return sure != null ? new SignPick(sure.Glyph, SureLetterReason) : default;
            }
            var weakest = Learned(null).FirstOrDefault();
            return weakest != null ? new SignPick(weakest.Glyph, Mastery.WhyReview(weakest)) : default;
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

        private bool TryForced(PickContext context, out SignPick pick)
        {
            pick = default;
            if (_override == null || !_override.TryNext(context, out var glyph) || !_catalog.IsUsable(glyph)) return false;
            bool isNew = !_progress.Contains(glyph);
            pick = new SignPick(_catalog.Find(glyph).Glyph, isNew ? NewReason : ReviewReason, isNew);
            return true;
        }
    }
}
