using System;
using System.Collections.Generic;
using SignQuest.UI;

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// Starting text for sign assets whose text is still empty: the core set of the game script (6 key words + 12
    /// letters) and the stand-ins. Applied by the catalog sync, never over text someone already wrote.
    /// </summary>
    public static class SignSeed
    {
        public sealed class SeedText
        {
            public SignKind Kind;
            public string Meaning, Handshape, Location, Movement, SeenAt;
            public SignTier Tier;
            public List<Confusable> Confusables = new List<Confusable>();
        }

        /// <summary>The demo script's must-work set: 6 words + 12 letters.</summary>
        public static readonly HashSet<string> Core = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "HELLO", "YES", "NO", "OPEN", "THANK-YOU", "STUCK", "PLEASE",
            "A", "B", "C", "E", "F", "H", "I", "L", "N", "O", "P", "T",
        };

        public static readonly IReadOnlyDictionary<string, SeedText> All = Build();

        private static Dictionary<string, SeedText> Build()
        {
            var all = new Dictionary<string, SeedText>(StringComparer.OrdinalIgnoreCase);
            Word(all, "HELLO", "“xin chào”", "Bàn tay mở, bốn ngón khép", "Cạnh trán",
                "Đưa tay từ trán ra ngoài, như chào kiểu nhà binh", "Bà Vú");
            Word(all, "YES", "“có”", "Nắm tay (như chữ S)", "Trước ngực",
                "Gập cổ tay lên xuống, như cái đầu đang gật", "Bà Vú");
            Word(all, "NO", "“không”", "Ngón trỏ và ngón giữa duỗi, ngón cái đối diện", "Trước ngực",
                "Chập hai ngón vào ngón cái một hai lần, như cái mỏ khép lại", "Người bán cá");
            Word(all, "OPEN", "“mở”", "Hai bàn tay phẳng, đặt sát cạnh nhau", "Trước ngực",
                "Tách hai tay ra hai bên, như mở hai cánh cửa", "Rương Tập Sự");
            Word(all, "THANK-YOU", "“cảm ơn”", "Bàn tay mở, bốn ngón khép", "Đầu ngón chạm cằm",
                "Đưa tay ra trước và xuống", "Rương Tập Sự");
            Letter(all, "B", "Bàn tay mở, bốn ngón khép thẳng, ngón cái gập ngang lòng bàn tay",
                ("4", "4 duỗi ngón cái ra ngoài."));
            all["B"].SeenAt = "Bảng chữ của Bà Vú";
            Letter(all, "C", "Các ngón và ngón cái cong lại thành hình chữ C",
                ("O", "O cho đầu các ngón chạm ngón cái, khép thành vòng tròn."));
            all["C"].SeenAt = "Bảng chữ của Bà Vú";
            Letter(all, "L", "Ngón trỏ duỗi thẳng lên, ngón cái duỗi ngang, các ngón khác gập");
            all["L"].SeenAt = "Rương Chữ";
            Letter(all, "I", "Ngón út duỗi thẳng lên, các ngón khác nắm, ngón cái đè lên",
                ("J", "J là chữ I vẽ thêm một móc câu."));
            all["I"].SeenAt = "Tiền sảnh Hầm Rễ Cây";

            Letter(all, "O", "Các ngón cong, đầu ngón chạm đầu ngón cái thành vòng tròn",
                ("C", "C hở, các ngón không chạm ngón cái."));
            Letter(all, "A", "Nắm tay, ngón cái dựng sát cạnh ngón trỏ",
                ("T", "T kẹp ngón cái giữa ngón trỏ và ngón giữa."), ("S", "S để ngón cái vắt ngang trước các ngón."));
            Letter(all, "T", "Nắm tay, ngón cái kẹp giữa ngón trỏ và ngón giữa",
                ("A", "A để ngón cái dựng ngoài, sát ngón trỏ."),
                ("N", "N kẹp ngón cái sâu hơn, giữa ngón giữa và ngón áp út."));
            Letter(all, "N", "Nắm tay, ngón cái kẹp giữa ngón giữa và ngón áp út",
                ("T", "T kẹp ngón cái giữa ngón trỏ và ngón giữa."));
            Letter(all, "E", "Các ngón gập xuống, đầu ngón đè lên ngón cái gập ngang lòng bàn tay",
                ("A", "A để ngón cái dựng ngoài, các ngón nắm chặt."));
            Letter(all, "F", "Ngón trỏ chạm ngón cái thành vòng, ba ngón còn lại duỗi thẳng",
                ("O", "O cong cả bàn tay thành vòng."));
            Letter(all, "H", "Ngón trỏ và ngón giữa duỗi khép nhau, chĩa ngang",
                ("U", "U chĩa hai ngón lên trên."));
            Letter(all, "P", "Ngón trỏ duỗi, ngón giữa chĩa xuống, ngón cái chạm giữa ngón giữa; cả bàn tay úp xuống",
                ("K", "K giống P nhưng chĩa lên."));
            all["STUCK"] = new SeedText
            {
                Kind = SignKind.Word, Meaning = "“bị kẹt”", Handshape = "Ngón trỏ và ngón giữa cong như chữ V",
                Location = "Trước cổ", Movement = "Chạm nhẹ đầu hai ngón vào cổ",
            };
            // Stand-in for STUCK while the game's segmenter drops its small motion (2026-11-16).
            all["PLEASE"] = new SeedText
            {
                Kind = SignKind.Word, Meaning = "“làm ơn / xin giúp”", Handshape = "Bàn tay mở, các ngón khép, lòng bàn tay áp vào ngực",
                Location = "Giữa ngực", Movement = "Xoa một vòng tròn trên ngực",
            };

            foreach (var pair in all) pair.Value.Tier = Core.Contains(pair.Key) ? SignTier.Core : SignTier.Extension;
            return all;
        }

        private static void Word(Dictionary<string, SeedText> all, string glyph, string meaning, string handshape,
            string location, string movement, string seenAt) =>
            all[glyph] = new SeedText
            {
                Kind = SignKind.Word, Meaning = meaning, Handshape = handshape, Location = location, Movement = movement,
                SeenAt = seenAt,
            };

        private static void Letter(Dictionary<string, SeedText> all, string glyph, string handshape,
            params (string glyph, string note)[] confusables)
        {
            var seed = new SeedText
            {
                Kind = SignKind.Letter, Meaning = "Chữ " + glyph, Handshape = handshape, Location = "Trước vai",
                Movement = "Giữ yên",
            };
            foreach (var (g, note) in confusables) seed.Confusables.Add(new Confusable { Glyph = g, Note = note });
            all[glyph] = seed;
        }
    }
}
