using System;
using System.Collections.Generic;
using SignQuest.Demo;
using SignQuest.UI;

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// Starting text for sign assets whose text is still empty: the demo round's signs (<see cref="DemoSigns"/>) plus
    /// the rest of the demo script's core set. Applied by the catalog sync, never over text someone already wrote.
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
            foreach (var d in DemoSigns.All)
            {
                var seed = new SeedText
                {
                    Kind = d.Kind, Meaning = d.Meaning, Handshape = d.Handshape, Location = d.Location,
                    Movement = d.Movement, SeenAt = d.SeenAt,
                };
                if (!string.IsNullOrEmpty(d.ConfusableGlyph))
                    seed.Confusables.Add(new Confusable { Glyph = d.ConfusableGlyph, Note = d.ConfusableNote });
                all[d.Glyph] = seed;
            }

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
