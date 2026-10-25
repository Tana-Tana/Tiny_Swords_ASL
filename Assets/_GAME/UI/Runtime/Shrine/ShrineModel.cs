using System.Collections.Generic;

namespace SignQuest.UI
{
    /// <summary>One box of the save summary: "SỔ KÝ HIỆU · 12 chữ · 13 từ".</summary>
    public sealed class ShrineStat
    {
        public string Caption;
        public string Value;
        /// <summary>Needs attention ("CẦN ÔN"): red frame and caption.</summary>
        public bool Warn;
    }

    /// <summary>What the save summary shows; <see cref="ShrineModel.Summary"/> turns it into the six boxes.</summary>
    public sealed class SaveSummary
    {
        public string QuestId;
        public string QuestTitle;
        public int Letters, Words;
        public int Seals, SealsTotal;
        public int Chests, ChestsTotal;
        public int Level, Coins;
        public int Review;
    }

    /// <summary>
    /// "Đền Ghi Nhớ" popup (UI_LAYOUT_SPEC §3.8, Shrine.dc.html): opened by signing one letter at the shrine; the
    /// game is saved, a 3×2 summary of the save, a note that the position is not saved, and two answers signed
    /// with the small camera: THANK-YOU (keep playing) or GOODBYE (save and quit). No succession board here.
    /// </summary>
    public sealed class ShrineModel
    {
        public const int ContinueChoice = 0;
        public const int QuitChoice = 1;

        public string ShrineName = "ĐỀN GHI NHỚ";
        /// <summary>"(27, 30)".</summary>
        public string Location;
        /// <summary>The letter signed to activate the shrine, and its score.</summary>
        public string ActivationGlyph;
        public int ActivationScore = -1;
        public string Title = "Đã lưu tiến trình";
        public List<ShrineStat> Stats = new List<ShrineStat>();
        public string Note = "Không lưu vị trí: lần sau Pim thức dậy ở nhà Bà Vú. Log học được ghi liên tục, không phụ thuộc save.";
        public List<SignChoiceInfo> Choices = new List<SignChoiceInfo>
        {
            new SignChoiceInfo { Glyph = "THANK-YOU", Meaning = "Tiếp tục chơi" },
            new SignChoiceInfo { Glyph = "GOODBYE", Meaning = "Lưu và thoát game" },
        };
        /// <summary>Answer the recognizer currently sees (teal frame); -1 for none.</summary>
        public int Highlighted = -1;

        /// <summary>"ĐỀN GHI NHỚ · (27, 30)".</summary>
        public string Header => string.IsNullOrEmpty(Location) ? ShrineName : $"{ShrineName} · {Location}";

        public bool HasActivation => !string.IsNullOrEmpty(ActivationGlyph);

        /// <summary>The six boxes of Shrine.dc.html, in order; review is flagged when anything is due.</summary>
        public static List<ShrineStat> Summary(SaveSummary save) => new List<ShrineStat>
        {
            new ShrineStat { Caption = "QUEST", Value = $"{save.QuestId} · {save.QuestTitle}" },
            new ShrineStat { Caption = "SỔ KÝ HIỆU", Value = $"{save.Letters} chữ · {save.Words} từ" },
            new ShrineStat { Caption = "ẤN", Value = $"{save.Seals} / {save.SealsTotal}" },
            new ShrineStat { Caption = "RƯƠNG ĐÃ MỞ", Value = $"{save.Chests} / {save.ChestsTotal}" },
            new ShrineStat { Caption = "LEVEL · COIN", Value = $"Lv {save.Level} · {save.Coins} coin" },
            new ShrineStat
            {
                Caption = "CẦN ÔN",
                Value = save.Review > 0 ? $"{save.Review} ký hiệu" : "Không có",
                Warn = save.Review > 0,
            },
        };
    }
}
