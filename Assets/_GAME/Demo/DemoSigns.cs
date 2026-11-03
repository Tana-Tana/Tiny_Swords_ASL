using System.Collections.Generic;
using SignQuest.UI;

namespace SignQuest.Demo
{
    /// <summary>
    /// The signs of the demo round (core set of the demo script): how to sign each one, what it is often confused
    /// with, and where the player meets it before learning it (locked cards in the Sign Book).
    /// </summary>
    public static class DemoSigns
    {
        public sealed class Info
        {
            public SignKind Kind;
            public string Glyph;
            public string Meaning;
            public string Handshape;
            public string Location;
            public string Movement;
            public string ConfusableGlyph;
            public string ConfusableNote;
            public string SeenAt;
        }

        public static readonly IReadOnlyList<Info> All = new[]
        {
            new Info
            {
                Kind = SignKind.Word, Glyph = "HELLO", Meaning = "“xin chào”",
                Handshape = "Bàn tay mở, bốn ngón khép", Location = "Cạnh trán",
                Movement = "Đưa tay từ trán ra ngoài, như chào kiểu nhà binh", SeenAt = "Bà Vú",
            },
            new Info
            {
                Kind = SignKind.Word, Glyph = "YES", Meaning = "“có”",
                Handshape = "Nắm tay (như chữ S)", Location = "Trước ngực",
                Movement = "Gập cổ tay lên xuống, như cái đầu đang gật", SeenAt = "Bà Vú",
            },
            new Info
            {
                Kind = SignKind.Word, Glyph = "NO", Meaning = "“không”",
                Handshape = "Ngón trỏ và ngón giữa duỗi, ngón cái đối diện", Location = "Trước ngực",
                Movement = "Chập hai ngón vào ngón cái một hai lần, như cái mỏ khép lại", SeenAt = "Bà Vú",
            },
            new Info
            {
                Kind = SignKind.Word, Glyph = "OPEN", Meaning = "“mở”",
                Handshape = "Hai bàn tay phẳng, đặt sát cạnh nhau", Location = "Trước ngực",
                Movement = "Tách hai tay ra hai bên, như mở hai cánh cửa", SeenAt = "Rương Tập Sự",
            },
            new Info
            {
                Kind = SignKind.Word, Glyph = "THANK-YOU", Meaning = "“cảm ơn”",
                Handshape = "Bàn tay mở, bốn ngón khép", Location = "Đầu ngón chạm cằm",
                Movement = "Đưa tay ra trước và xuống", SeenAt = "Rương Tập Sự",
            },
            new Info
            {
                Kind = SignKind.Letter, Glyph = "B", Meaning = "Chữ B",
                Handshape = "Bàn tay mở, bốn ngón khép thẳng, ngón cái gập ngang lòng bàn tay",
                Location = "Trước vai", Movement = "Giữ yên",
                ConfusableGlyph = "4", ConfusableNote = "ngón cái duỗi ra ngoài.", SeenAt = "Goblin",
            },
            new Info
            {
                Kind = SignKind.Letter, Glyph = "C", Meaning = "Chữ C",
                Handshape = "Các ngón và ngón cái cong lại thành hình chữ C", Location = "Trước vai",
                Movement = "Giữ yên",
                ConfusableGlyph = "O", ConfusableNote = "đầu các ngón chạm ngón cái, khép thành vòng tròn.",
                SeenAt = "Goblin",
            },
            new Info
            {
                Kind = SignKind.Letter, Glyph = "L", Meaning = "Chữ L",
                Handshape = "Ngón trỏ duỗi thẳng lên, ngón cái duỗi ngang, các ngón khác gập",
                Location = "Trước vai", Movement = "Giữ yên", SeenAt = "Học Viện (chưa mở)",
            },
            new Info
            {
                Kind = SignKind.Letter, Glyph = "I", Meaning = "Chữ I",
                Handshape = "Ngón út duỗi thẳng lên, các ngón khác nắm, ngón cái đè lên",
                Location = "Trước vai", Movement = "Giữ yên",
                ConfusableGlyph = "J", ConfusableNote = "J là chữ I vẽ thêm một móc câu.", SeenAt = "Học Viện (chưa mở)",
            },
        };

        public static Info Find(string glyph)
        {
            foreach (var info in All)
                if (string.Equals(info.Glyph, glyph, System.StringComparison.OrdinalIgnoreCase)) return info;
            return null;
        }

        public static SignLessonInfo Lesson(string glyph, string firstReward = "+5 coin · +15 EXP")
        {
            var i = Find(glyph);
            if (i == null) return new SignLessonInfo { Kind = SignKind.Word, Glyph = glyph, Meaning = glyph, FirstReward = firstReward };
            return new SignLessonInfo
            {
                Kind = i.Kind, Glyph = i.Glyph, Meaning = i.Meaning, Handshape = i.Handshape, Location = i.Location,
                Movement = i.Movement, ConfusableGlyph = i.ConfusableGlyph, ConfusableNote = i.ConfusableNote,
                FirstReward = firstReward,
            };
        }

        public static string Meaning(string glyph) => Find(glyph)?.Meaning ?? glyph;

        /// <summary>Hint that grows with the number of misses: 1 handshape, 2 where and how, 3 what it is confused with.</summary>
        public static HintInfo Hint(string glyph, int level)
        {
            var i = Find(glyph);
            if (i == null) return null;
            level = level < 1 ? 1 : level > 3 ? 3 : level;
            string text = level == 1 ? i.Handshape
                : level == 2 ? $"{i.Handshape}. {i.Location}; {i.Movement.ToLowerInvariant()}."
                : string.IsNullOrEmpty(i.ConfusableGlyph)
                    ? $"{i.Location}; {i.Movement.ToLowerInvariant()}. Ký chậm, rõ, rồi giữ yên."
                    : $"Đừng nhầm với {i.ConfusableGlyph}: {i.ConfusableNote}";
            return new HintInfo { Level = level, Text = text };
        }
    }
}
