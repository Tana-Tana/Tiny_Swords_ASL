using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SignQuest.UI
{
    public enum SignBookTab
    {
        Letters,
        Words,
        /// <summary>Signs that need review: low accuracy, often confused, or unused for a week.</summary>
        Review,
    }

    public enum SignBookSort
    {
        /// <summary>"A → Z".</summary>
        Alphabet,
        /// <summary>"Mới học gần nhất": last learned first.</summary>
        Recent,
        /// <summary>"Yếu nhất": lowest accuracy first.</summary>
        Weakest,
    }

    /// <summary>One sign in the book, learned or not.</summary>
    public sealed class SignBookEntry
    {
        public SignKind Kind;
        public string Glyph;
        /// <summary>Vietnamese meaning: "xin chào".</summary>
        public string Meaning;
        public bool Learned = true;
        public SignMedal Medal = SignMedal.New;
        /// <summary>Accuracy in percent; -1 before enough attempts ("—").</summary>
        public int Accuracy = -1;
        /// <summary>Why it needs review ("HAY SAI", "NHẦM S", "8 NGÀY"); empty when it does not.</summary>
        public string ReviewTag;
        /// <summary>Not learned yet: where the player meets it ("trại quái Tây").</summary>
        public string SeenAt;
        /// <summary>Higher = learned later (for the "Mới học gần nhất" order).</summary>
        public int LearnedOrder;

        public bool NeedsReview => Learned && !string.IsNullOrEmpty(ReviewTag);
    }

    /// <summary>
    /// "Sổ Ký Hiệu" popup (UI_LAYOUT_SPEC §3.5, Dictionary.dc.html): three tabs, a search box and a grid of cards.
    /// Holds the whole book; <see cref="Visible"/> is what the grid shows for the current tab, sort and query.
    /// </summary>
    public sealed class SignBookModel
    {
        public const int Columns = 6;

        public List<SignBookEntry> Entries = new List<SignBookEntry>();
        public int LetterTotal = 26;
        public int WordTotal = 100;
        public SignBookTab Tab = SignBookTab.Words;
        public SignBookSort Sort = SignBookSort.Recent;
        /// <summary>Search text; matches the sign or its meaning, accents ignored, across both kinds.</summary>
        public string Query = "";

        public bool Searching => !string.IsNullOrWhiteSpace(Query);

        /// <summary>Switches tab and picks that tab's usual order.</summary>
        public void SelectTab(SignBookTab tab)
        {
            Tab = tab;
            Sort = DefaultSort(tab);
        }

        public static SignBookSort DefaultSort(SignBookTab tab) =>
            tab == SignBookTab.Letters ? SignBookSort.Alphabet : tab == SignBookTab.Words ? SignBookSort.Recent : SignBookSort.Weakest;

        public static SignBookSort NextSort(SignBookSort sort) => (SignBookSort)(((int)sort + 1) % 3);

        public static string SortLabel(SignBookSort sort) =>
            sort == SignBookSort.Alphabet ? "A → Z" : sort == SignBookSort.Recent ? "Mới học gần nhất" : "Yếu nhất";

        public static string TabLabel(SignBookTab tab) =>
            tab == SignBookTab.Letters ? "Chữ cái" : tab == SignBookTab.Words ? "Từ" : "Cần ôn";

        /// <summary>"12 / 26" (learned / total) for letters and words, the count for review.</summary>
        public string TabCount(SignBookTab tab)
        {
            switch (tab)
            {
                case SignBookTab.Letters: return $"{Learned(SignKind.Letter)} / {LetterTotal}";
                case SignBookTab.Words: return $"{Learned(SignKind.Word)} / {WordTotal}";
                default: return Entries.Count(e => e.NeedsReview).ToString(CultureInfo.InvariantCulture);
            }
        }

        public string Title => Searching ? $"Tìm “{Query.Trim()}”" : TabLabel(Tab);

        public string Caption
        {
            get
            {
                if (Searching) return $"{Visible().Count} kết quả trong Sổ";
                switch (Tab)
                {
                    case SignBookTab.Letters: return "Ô “?”: chữ chưa học, dạy khi gặp lần đầu";
                    case SignBookTab.Words: return "Ô “?”: từ chưa học, dạy khi gặp lần đầu";
                    default:
                        return "Tỉ lệ đúng < 70%, hay nhầm, hoặc ≥ 7 ngày chưa dùng. Quái và rương ưu tiên các ký hiệu này";
                }
            }
        }

        /// <summary>Cards of the current tab (or search), in the current order; unlearned ones last.</summary>
        public List<SignBookEntry> Visible()
        {
            IEnumerable<SignBookEntry> shown;
            if (Searching)
            {
                // Unlearned signs stay hidden: their name would give the lesson away.
                string query = Normalize(Query.Trim());
                shown = Entries.Where(e => e.Learned && Matches(e, query));
            }
            else if (Tab == SignBookTab.Review)
            {
                shown = Entries.Where(e => e.NeedsReview);
            }
            else
            {
                var kind = Tab == SignBookTab.Letters ? SignKind.Letter : SignKind.Word;
                shown = Entries.Where(e => e.Kind == kind);
            }

            // OrderBy is stable: equal keys keep the book's order.
            var learnedFirst = shown.OrderBy(e => e.Learned ? 0 : 1);
            switch (Sort)
            {
                case SignBookSort.Alphabet:
                    return learnedFirst.ThenBy(e => e.Glyph, StringComparer.OrdinalIgnoreCase).ToList();
                case SignBookSort.Recent:
                    return learnedFirst.ThenByDescending(e => e.LearnedOrder).ToList();
                default:
                    return learnedFirst.ThenBy(e => e.Accuracy < 0 ? int.MaxValue : e.Accuracy).ToList();
            }
        }

        public int MedalCount(SignMedal medal) => Entries.Count(e => e.Learned && e.Medal == medal);

        private int Learned(SignKind kind) => Entries.Count(e => e.Learned && e.Kind == kind);

        // ---- Card text ----

        /// <summary>Glyph size step of a card: 0 = one letter (big), 1 = up to 6 chars, 2 = longer words.</summary>
        public static int GlyphSizeIndex(string glyph)
        {
            int length = glyph?.Length ?? 0;
            return length > 6 ? 2 : length > 1 ? 1 : 0;
        }

        /// <summary>92 → "92%", -1 → "—".</summary>
        public static string AccuracyLabel(int accuracy) =>
            accuracy < 0 ? "—" : accuracy.ToString(CultureInfo.InvariantCulture) + "%";

        public static string LockedMeaning(SignBookEntry entry) => "Chưa học · gặp ở " + entry.SeenAt;

        // ---- Search ----

        public static bool Matches(SignBookEntry entry, string normalizedQuery) =>
            Normalize(entry.Glyph).Contains(normalizedQuery) || Normalize(entry.Meaning).Contains(normalizedQuery);

        /// <summary>Lower case without Vietnamese accents ("Đói" → "doi"), so players can type without them.</summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var decomposed = text.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);
            foreach (char c in decomposed)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    builder.Append(c);
            return builder.ToString();
        }
    }
}
