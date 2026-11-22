using System.Collections.Generic;

namespace SignQuest.UI
{
    /// <summary>
    /// "Học Viện" lesson board: the lesson set split into new signs (learned in order, first time rewarded) and
    /// review (practice again, no coin or EXP, so learning twice is not an EXP farm).
    /// </summary>
    public sealed class AcademyModel
    {
        public const string NextTag = "HỌC TIẾP";

        public string Title = "HỌC VIỆN";
        /// <summary>"Pháp sư Lam".</summary>
        public string Teacher;
        public string NewCaption = "Học lần đầu · +15 EXP · +5 coin · học lần lượt từ trái sang";
        public string ReviewCaption = "Ôn lại · không có coin, EXP";
        public List<SignBookEntry> New = new List<SignBookEntry>();
        public List<SignBookEntry> Review = new List<SignBookEntry>();
        /// <summary>The new sign to learn now; null when every sign of the set is learned.</summary>
        public string NextGlyph;

        public string NewEmpty = "Đã học hết bộ chữ của Học Viện";
        public string ReviewEmpty = "Chưa có chữ nào để ôn";
    }
}
