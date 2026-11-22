using System.Collections.Generic;
using System.IO;
using System.Linq;
using SignQuest.UI;
using UnityEditor;
using UnityEngine;

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// The quest, dialogue and region assets of Chapter 0–1 (kịch bản cảnh 0–9). Each asset is created only when missing,
    /// so text tuned in the Inspector survives a rebuild.
    /// </summary>
    public static class Chapter01Assets
    {
        public const string Content = "Assets/_GAME/Game/Content";

        // ---- quests ----

        /// <summary>The chapter's quests in story order, created when missing.</summary>
        public static QuestDefinition[] Quests()
        {
            var m08 = Quest("M08", "CHƯƠNG 1", "Hầm D1 · Thử thách thứ nhất", null,
                Step("Vào Hầm D1 (YES)", "enter:d1"),
                Step("Mở cửa rune (F rồi OPEN)", "open:cua-rune"),
                Step("Chọn đúng cửa: A hay T?", "open:phong-cap-at"),
                Step("Nhận Ấn Đất", "seal:an-dat"),
                Step("Xem lại Sổ Ký Hiệu (phím B)", "book:open"));
            var m07 = Quest("M07", "CHƯƠNG 1", "Goblin ở bìa làng", m08,
                Step("Ra bìa làng giúp Bà Vú (xin giúp)", "talk:ba-vu-bi-vay"),
                Step("Đuổi goblin thứ nhất", "defeat:goblin-1"),
                Step("Đuổi goblin thứ hai", "defeat:goblin-2", 20));
            var m06 = Quest("M06", "CHƯƠNG 1", "Đền Ghi Nhớ", m07,
                Step("Kích hoạt Đền (C) và lưu (YES)", "save:den-ghi-nho"));
            var m05 = Quest("M05", "CHƯƠNG 1", "Học Viện", m06,
                Step("Gặp Pháp sư Lam ở Học Viện", "talk:phap-su-lam"),
                Step("Học chữ B, C, L, I", "academy:hoc-vien", 20));
            var m04 = Quest("M04", "CHƯƠNG 1", "Lâu đài Bình Minh", m05,
                Step("Mở cổng lâu đài (OPEN)", "open:cong-lau-dai"),
                Step("Dự Lễ Chọn Kế Vị (HELLO)", "talk:le-chon-ke-vi", 10));
            var m03 = Quest("M03", "CHƯƠNG 0", "Rương Tập Sự", m04,
                Step("Mở Rương Tập Sự bên hồ (OPEN)", "open:ruong-tap-su"),
                Step("Luyện ở Trạm Luyện Tập (nhà lính)", "station:done"),
                Step("Mở Sổ Ký Hiệu (phím B)", "book:open"));
            var m02 = Quest("M02", "CHƯƠNG 0", "Không ai hiểu", m03,
                Step("Chào dân làng (HELLO)", "talk:dan-lang-1"),
                Step("Trả lời người bán hàng (NO)", "talk:dan-lang-2", 10));
            var m01 = Quest("M01", "CHƯƠNG 0", "Buổi sáng ở làng", m02, Step("Chào Bà Vú (HELLO, YES)", "talk:ba-vu", 10));
            // M03 was the last quest of plan 1: link it to M04 once.
            if (m03.Next == null)
            {
                m03.Next = m04;
                EditorUtility.SetDirty(m03);
            }
            AssetDatabase.SaveAssets();
            return new[] { m01, m02, m03, m04, m05, m06, m07, m08 };
        }

        private static QuestStepDef Step(string text, string on, int exp = 0) =>
            new QuestStepDef { Text = text, CompleteOn = on, RewardExp = exp };

        private static QuestDefinition Quest(string id, string chapter, string title, QuestDefinition next, params QuestStepDef[] steps)
        {
            string path = $"{Content}/Quests/{id}.asset";
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (quest != null) return quest;
            EnsureFolder($"{Content}/Quests");
            quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.Id = id;
            quest.Type = QuestType.Main;
            quest.Chapter = chapter;
            quest.Title = title;
            quest.Next = next;
            quest.Steps = steps.ToList();
            AssetDatabase.CreateAsset(quest, path);
            return quest;
        }

        // ---- dialogues ----

        public static Dictionary<string, DialogueAsset> Dialogues()
        {
            var again = Dialogue("BaVu_Again", "Bà Vú", null, null,
                Line("“Đi cẩn thận nhé cháu! Xong việc thì ghé Trạm Luyện Tập ở nhà lính phía bắc mà ôn bài.”", null,
                    Card("HELLO", "“Vâng, chào bà”", toast: "Bà Vú cười hiền."),
                    Card("THANK-YOU", "“Cảm ơn bà”", toast: "Bà Vú: “Ngoan lắm!”")));
            var nanny = Dialogue("BaVu_M01", "Bà Vú", "M01 · Buổi sáng ở làng", again,
                Line("“Pim dậy rồi à? Chào bà một tiếng nào.”",
                    "Bà Vú: “Pim dậy rồi à? Chào bà đi cháu!” Ký đúng 3 lần để thêm HELLO vào Sổ.",
                    Card("HELLO", "“Cháu chào bà ạ”", next: 1)),
                Line("“Ngoan lắm! Cháu có đói không?”",
                    "Bà Vú hỏi “Cháu có đói không?”. Học YES để trả lời bà.",
                    Card("YES", "“Có ạ, cháu đói”", toast: "Bà Vú: “Vậy ăn sáng thôi! Ăn xong ra làng chào mọi người nhé.”"),
                    Card("NO", "“Cháu không đói”", toast: "Bà Vú: “Không đói à? Vậy ra làng chào mọi người nhé.”")));
            if (string.IsNullOrEmpty(nanny.IntroChapter))
            {
                nanny.IntroChapter = "CHƯƠNG 0";
                nanny.IntroDescription = "Người nuôi Pim từ nhỏ, hiểu Pim hơn ai hết.";
                nanny.IntroLocation = "Nhà Bà Vú · Làng Khởi Đầu";
                EditorUtility.SetDirty(nanny);
            }
            var villager1 = Dialogue("DanLang1", "Dân làng", "M02 · Không ai hiểu", null,
                Line("“Ơ, cậu bé này làng mình à? Làm gì mà vẫy tay thế?”", null,
                    Card("HELLO", "“Chào bác”", toast: "Dân làng lắc đầu, không hiểu Pim.")));
            var villager2 = Dialogue("DanLang2", "Người bán hàng", "M02 · Không ai hiểu", null,
                Line("“Cậu muốn mua gì à?”",
                    "Người bán hàng hỏi “Cậu muốn mua gì à?”. Học NO để trả lời.",
                    Card("NO", "“Không ạ”", toast: "Người bán hàng nhún vai. Không ai ở đây hiểu ký hiệu…")));

            var herald = Dialogue("LeChonKeVi", "Quan chủ lễ", "M04 · Lâu đài Bình Minh", null,
                Line("“Lễ Chọn Kế Vị bắt đầu! Hoàng tử út Pim… hạng 50 trên 50. Chào các vị đi chứ?”", null,
                    Card("HELLO", "“Kính chào các vị”", toast: "Hạng 50/50 · Pim đứng chót bảng")));
            var mage = Dialogue("PhapSuLam", "Pháp sư Lam", "M05 · Học Viện", null,
                Line("“Ta là Lam. Người ta bảo cháu không học nổi chữ nào… Chào ta xem.”", null,
                    Card("HELLO", "“Cháu chào thầy”", next: 1)),
                Line("“Học Viện dạy chữ cái bằng tay. Cháu muốn học chứ?”", null,
                    Card("YES", "“Cháu muốn ạ”", toast: "Pháp sư Lam: “Vào Học Viện, bắt đầu từ chữ B.”")));
            if (string.IsNullOrEmpty(mage.IntroChapter))
            {
                mage.IntroChapter = "CHƯƠNG 1";
                mage.IntroDescription = "Thầy dạy chữ cái ở Học Viện, người đầu tiên tin Pim học được.";
                mage.IntroLocation = "Học Viện · Lâu Đài Bình Minh";
                EditorUtility.SetDirty(mage);
            }
            var besieged = Dialogue("BaVu_BiVay", "Bà Vú", "M07 · Goblin ở bìa làng", null,
                Line("“Pim! Goblin chặn đường bà rồi. Lúc nào bí quá, cứ ký xin giúp là có gợi ý.”",
                    "Bà Vú dạy cách xin giúp: ký khi bí để mở gợi ý.",
                    Card("STUCK", "“Bà giúp cháu với”", fallback: "PLEASE", toast: "Bà Vú: “Giỏi! Giờ đuổi bọn goblin đi!”")));
            // Two lines because the recognizer listens for one kind at a time: words first (STUCK for the hint, signed
            // live in scene 8), then the letter doors. T before A, so a door taught first does not give the answer away.
            var pairRoomLines = new[]
            {
                Line("Trước phòng có bia đá: “Bí thì ký xin giúp để có gợi ý. Sẵn sàng thì ký OPEN.”", null,
                    new DialogueChoice { Sign = "STUCK", FallbackSign = "PLEASE", Meaning = "“Bí quá, giúp tôi với”", NextLine = 1, HintSign = "A", HintLevel = 3 },
                    Card("OPEN", "Vào phòng", next: 1)),
                Line("Hai cánh cửa khắc T và A. Trên tường: “Ngón cái dựng ngoài nắm tay mới là lối ra.”",
                    "Cửa khắc chữ cái. Học chữ trên cửa rồi chọn.",
                    Card("T", "Cửa T", next: 1, toast: "Cửa T đứng im. Sai cửa rồi!"),
                    Card("A", "Cửa A")),
            };
            var pairRoom = Dialogue("PhongCap_AT", "Phòng cặp dễ nhầm", "M08 · Hầm D1", null, pairRoomLines);
            // The first build made one mixed line (word hint + letter doors), which cannot be signed: upgrade it in place.
            if (pairRoom.Lines.Count == 1)
            {
                pairRoom.Lines = pairRoomLines.ToList();
                EditorUtility.SetDirty(pairRoom);
            }
            AssetDatabase.SaveAssets();
            return new Dictionary<string, DialogueAsset>
            {
                ["BaVu_M01"] = nanny, ["BaVu_Again"] = again, ["DanLang1"] = villager1, ["DanLang2"] = villager2,
                ["LeChonKeVi"] = herald, ["PhapSuLam"] = mage, ["BaVu_BiVay"] = besieged, ["PhongCap_AT"] = pairRoom,
            };
        }

        private static DialogueLine Line(string text, string teach, params DialogueChoice[] cards) =>
            new DialogueLine { Text = text, TeachContext = teach, Choices = cards.ToList() };

        private static DialogueChoice Card(string sign, string meaning, int next = -1, string fallback = null, string toast = null) =>
            new DialogueChoice { Sign = sign, FallbackSign = fallback, Meaning = meaning, NextLine = next, RewardToast = toast };

        private static DialogueAsset Dialogue(string file, string npc, string quest, DialogueAsset after, params DialogueLine[] lines)
        {
            string path = $"{Content}/Dialogue/{file}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(path);
            if (asset != null) return asset;
            EnsureFolder($"{Content}/Dialogue");
            asset = ScriptableObject.CreateInstance<DialogueAsset>();
            asset.NpcName = npc;
            asset.QuestLabel = quest;
            asset.Lines = lines.ToList();
            asset.AfterFirstTime = after;
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ---- regions ----

        public static Dictionary<string, RegionDefinition> Regions()
        {
            var village = Region("lang-khoi-dau", "Làng Khởi Đầu", "Chương 0", "CHƯƠNG 0", 1,
                Point(AreaPointKind.Npc, "Bà Vú", "Nhà phía đông làng"),
                Point(AreaPointKind.Place, "Trạm Luyện Tập", "Nhà lính phía bắc"),
                Point(AreaPointKind.Place, "Đền Ghi Nhớ", "Lưu tiến trình"),
                Point(AreaPointKind.Chest, "Rương Ôn", "Hồi lại mỗi ngày"));
            var outskirts = Region("bia-lang", "Bìa Làng", "Chương 0 · cao nguyên phía tây", "CHƯƠNG 0", 2,
                Point(AreaPointKind.Guard, "Goblin", "Chặn đường bìa làng"),
                Point(AreaPointKind.Guard, "Goblin lang thang", "Quay lại mỗi ngày"));
            var castle = Region("lau-dai", "Lâu Đài Bình Minh", "Chương 1", "CHƯƠNG 1", 2,
                Point(AreaPointKind.Place, "Học Viện", "Dạy chữ B, C, L, I"),
                Point(AreaPointKind.Npc, "Pháp sư Lam", "Thầy dạy chữ cái"),
                Point(AreaPointKind.Npc, "Quan chủ lễ", "Lễ Chọn Kế Vị"));
            var island = Region("dao-nho", "Đảo Nhỏ", "Chương 0 · phía đông làng", "CHƯƠNG 0", 1,
                Point(AreaPointKind.Chest, "Rương ẩn", "Ai chịu khám phá mới thấy", hidden: true));
            var dungeon = Region("ham-d1", "Hầm D1 · Hầm Rễ Cây", "Chương 1 · Thử thách thứ nhất", "CHƯƠNG 1", 4,
                Point(AreaPointKind.Place, "Cửa rune", "Khắc chữ F"),
                Point(AreaPointKind.Place, "Phòng cặp dễ nhầm", "A hay T?"),
                Point(AreaPointKind.Chest, "Ấn Đất", "Phần thưởng của hầm"));
            AssetDatabase.SaveAssets();
            return new Dictionary<string, RegionDefinition>
            {
                ["lang-khoi-dau"] = village, ["bia-lang"] = outskirts, ["lau-dai"] = castle, ["dao-nho"] = island, ["ham-d1"] = dungeon,
            };
        }

        private static RegionPoint Point(AreaPointKind kind, string name, string detail, bool hidden = false) =>
            new RegionPoint { Kind = kind, Name = name, Detail = detail, Hidden = hidden };

        private static RegionDefinition Region(string id, string name, string subtitle, string chapter, int level,
            params RegionPoint[] points)
        {
            string path = $"{Content}/Regions/{id}.asset";
            var region = AssetDatabase.LoadAssetAtPath<RegionDefinition>(path);
            if (region != null) return region;
            EnsureFolder($"{Content}/Regions");
            region = ScriptableObject.CreateInstance<RegionDefinition>();
            region.Id = id;
            region.Name = name;
            region.Subtitle = subtitle;
            region.Chapter = chapter;
            region.RecommendedLevel = level;
            region.Points = points.ToList();
            AssetDatabase.CreateAsset(region, path);
            return region;
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
