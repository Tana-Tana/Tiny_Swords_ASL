using System.Collections.Generic;
using System.IO;
using System.Linq;
using SignQuest.UI;
using UnityEditor;
using UnityEngine;

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// The quest, dialogue and region assets of Chapter 0–1, following "Kịch bản game chi tiết (3 khu vực đầu)": Chapter 0
    /// is the village tutorial M01–M05 (T0–T11), the castle M06–M07, the outskirts M09 and Hầm D1 M10 (M08, the castle
    /// courtyard, is not built yet: M07 goes on to M09). Each asset is created only when missing, so text tuned in the
    /// Inspector survives a rebuild, unless <see cref="Rewrite"/> is set: the content builder sets it once, when the
    /// content scene moves to layout v3 (the quest order changed, so the old assets are rewritten from here).
    /// </summary>
    public static class Chapter01Assets
    {
        public const string Content = "Assets/_GAME/Game/Content";

        /// <summary>Overwrite existing assets with the text below (one-off content upgrade).</summary>
        public static bool Rewrite;

        // ---- quests ----

        /// <summary>The chapter's quests in story order, created when missing.</summary>
        public static QuestDefinition[] Quests()
        {
            var m10 = Quest("M10", "CHƯƠNG 1", "Thử thách thứ nhất", null,
                Step("Vào Hầm D1 (YES)", "enter:d1"),
                Step("Mở cửa rune (F rồi OPEN)", "open:cua-rune"),
                Step("Chọn đúng cửa: A hay T?", "open:phong-cap-at"),
                Step("Nhận Ấn Đất", "seal:an-dat"),
                Step("Xem lại Sổ Ký Hiệu (phím B)", "book:open"));
            var m09 = Quest("M09", "CHƯƠNG 1", "Goblin vây Bà Vú", m10,
                Step("Ra bìa làng giúp Bà Vú", "talk:ba-vu-bi-vay"),
                Step("Đuổi goblin thứ nhất", "defeat:goblin-1"),
                Step("Đuổi goblin thứ hai", "defeat:goblin-2", 150, 40));
            var m07 = Quest("M07", "CHƯƠNG 1", "Ngôn Tay đầu tiên", m09,
                Step("Gặp Pháp sư Lam ở Học Viện", "talk:phap-su-lam"),
                Step("Học chữ O, F, H, P ở Học Viện", "academy:hoc-vien", 120, 50));
            var m06 = Quest("M06", "CHƯƠNG 1", "Lời triệu về lâu đài", m07,
                Step("Lên cầu thang, ký mở cổng lâu đài (OPEN)", "open:cong-lau-dai", toast:
                    "Lính lâu đài: “Nhà vua triệu các hoàng tử!” Cầu thang lên lâu đài đã mở."),
                Step("Dự Lễ Chọn Kế Vị (HELLO)", "talk:le-chon-ke-vi", 80, 30));
            var m05 = Quest("M05", "CHƯƠNG 0", "Goblin trộm bánh", m06,
                Step("Nghe Trưởng làng (học ký xin giúp)", "talk:truong-lang"),
                Step("Đuổi goblin lạc phía tây làng (B)", "defeat:goblin-lac"),
                Step("Mở cửa rune ở tiền sảnh hầm (I rồi OPEN)", "open:cua-rune-tien-sanh",
                    toast: "Goblin bỏ chạy vào tiền sảnh Hầm Rễ Cây, mang theo bánh của Bà Vú!"),
                Step("Lưu ở Đền làng (C rồi YES)", "save:den-ghi-nho", 120, 40,
                    "Trưởng làng: “Đền ghi lại mọi điều con đã học. Ghé Đền giữa làng nhé.”"));
            var m04 = Quest("M04", "CHƯƠNG 0", "Tập ở Trạm", m05,
                Step("Luyện 1 lượt ở Trạm Luyện Tập", "station:done",
                    toast: "Bà Vú: “Ký hiệu cũng như cơm, ngày nào cũng phải ăn.” Trạm ở nhà lính phía bắc."),
                Step("Mở Sổ Ký Hiệu (phím B)", "book:open", 40, 20));
            var m03 = Quest("M03", "CHƯƠNG 0", "Bảng chữ và chiếc rương", m04,
                Step("Học B, C ở bảng chữ trước nhà Bà Vú", "academy:bang-chu",
                    toast: "Bà Vú: “Mẹ con dạy bà mấy chữ này đấy.”"),
                Step("Mở Rương Tập Sự bên hồ (OPEN)", "open:ruong-tap-su",
                    toast: "Bà Vú: “Rương này chỉ mở khi con ký ‘mở’.”"),
                Step("Mở Rương Chữ phía tây làng", "open:ruong-chu", 50, 20,
                    "Bà Vú: “Rương sau hàng rào khắc chữ lạ lắm.”"));
            var m02 = Quest("M02", "CHƯƠNG 0", "Không ai hiểu", m03,
                Step("Chào dân làng (HELLO)", "talk:dan-lang-1"),
                Step("Trả lời người bán cá (NO)", "talk:dan-lang-2"),
                Step("Chào dân làng thứ ba (HELLO)", "talk:dan-lang-3"),
                Step("Gặp ông lão bên hồ", "talk:ong-lao", 40, 20));
            var m01 = Quest("M01", "CHƯƠNG 0", "Buổi sáng ở làng", m02,
                Step("Kiểm tra camera", CameraCheckFlow.EventId),
                Step("Chào Bà Vú (HELLO, YES)", "talk:ba-vu", 20, 10, "Bà Vú: “Pim dậy rồi à? Lại đây với bà.”"));
            AssetDatabase.SaveAssets();
            return new[] { m01, m02, m03, m04, m05, m06, m07, m09, m10 };
        }

        private static QuestStepDef Step(string text, string on, int exp = 0, int coins = 0, string toast = null) =>
            new QuestStepDef { Text = text, CompleteOn = on, RewardExp = exp, RewardCoins = coins, StartToast = toast };

        private static QuestDefinition Quest(string id, string chapter, string title, QuestDefinition next, params QuestStepDef[] steps)
        {
            string path = $"{Content}/Quests/{id}.asset";
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (quest != null && !Rewrite) return quest;
            if (quest == null)
            {
                EnsureFolder($"{Content}/Quests");
                quest = ScriptableObject.CreateInstance<QuestDefinition>();
                AssetDatabase.CreateAsset(quest, path);
            }
            quest.Id = id;
            quest.Type = QuestType.Main;
            quest.Chapter = chapter;
            quest.Title = title;
            quest.Next = next;
            quest.Steps = steps.ToList();
            EditorUtility.SetDirty(quest);
            return quest;
        }

        /// <summary>Quest files no longer in the story (M08 until the castle courtyard is built).</summary>
        public static void DeleteRetired()
        {
            const string path = Content + "/Quests/M08.asset";
            if (AssetDatabase.LoadAssetAtPath<QuestDefinition>(path) != null && AssetDatabase.DeleteAsset(path))
                Debug.Log("[Game] Retired " + path + " (M08 · Sân lâu đài is not built yet)");
        }

        // ---- dialogues ----

        public static Dictionary<string, DialogueAsset> Dialogues()
        {
            var again = Dialogue("BaVu_Again", "Bà Vú", null, null,
                Line("“Đi cẩn thận nhé cháu! Việc tiếp theo ở góc phải màn hình đấy.”", null,
                    Card("HELLO", "“Vâng, chào bà”", toast: "Bà Vú cười hiền."),
                    Card("THANK-YOU", "“Cảm ơn bà”", toast: "Bà Vú: “Ngoan lắm!”")));
            var nanny = Dialogue("BaVu_M01", "Bà Vú", "M01 · Buổi sáng ở làng", again,
                Line("“Pim dậy rồi à? Chào bà trước đã nào.”",
                    "Bà Vú: “Chào bà trước đã nào.” Ký đúng 3 lần để thêm HELLO vào Sổ.",
                    Card("HELLO", "“Cháu chào bà ạ”", next: 1)),
                Line("“Ngoan lắm! Đói không con?”",
                    "Bà Vú hỏi “Đói không con?”. Học YES để trả lời bà.",
                    Card("HUNGRY", "“Có ạ, cháu đói”", fallback: "YES",
                        toast: "Bà Vú: “Vậy ăn sáng thôi! Ăn xong ra làng chào mọi người nhé.”")));
            Intro(nanny, "CHƯƠNG 0", "Người nuôi Pim từ nhỏ, hiểu Pim hơn ai hết.", "Nhà Bà Vú · Làng Khởi Đầu");

            var villager1 = Dialogue("DanLang1", "Dân làng", "M02 · Không ai hiểu", null,
                Line("“Ơ, Pim đấy à? Làm gì mà vẫy tay thế?”", null,
                    Card("HELLO", "“Cháu chào bác”", toast: "Dân làng lắc đầu, không hiểu Pim.")));
            var villager2 = Dialogue("DanLang2", "Người bán cá", "M02 · Không ai hiểu", null,
                Line("“Cậu muốn mua cá à?”",
                    "Người bán cá hỏi “Cậu muốn mua cá à?”. Học NO để trả lời.",
                    Card("NO", "“Không ạ”", toast: "Người bán cá nhún vai. Không ai ở đây hiểu ký hiệu…")));
            var villager3 = Dialogue("DanLang3", "Dân làng", "M02 · Không ai hiểu", null,
                Line("“Cháu chào ai thế? Ta chẳng hiểu gì cả.”", null,
                    Card("HELLO", "“Cháu chào bà”", toast: "Lại lắc đầu… Hình như ông lão bên hồ biết ký hiệu.")));
            var oldMan = Dialogue("OngLao", "Ông lão", "M02 · Không ai hiểu", null,
                Line("“Ta thấy cháu ký với cả làng. Ký lại HELLO cho ta xem nào.”", null,
                    Card("HELLO", "“Cháu chào ông”", next: 1)),
                Line("“Cháu làm chậm lại xem. Ký sai thì có gợi ý, sai nữa thì gợi ý rõ hơn. Bí thì bấm Tab.”", null,
                    Card("HELLO", "“Vâng ạ”", toast: "Ông lão: “Bà Vú có cái bảng chữ trước nhà đấy, về mà học.”")));
            Intro(oldMan, "CHƯƠNG 0", "Người duy nhất trong làng còn nhớ ký hiệu.", "Bên hồ · Làng Khởi Đầu");

            var chiefAgain = Dialogue("TruongLang_Again", "Trưởng làng", null, null,
                Line("“Goblin chạy về phía tây làng. Bí quá thì cứ ký xin giúp nhé.”", null,
                    Card("HELLO", "“Vâng ạ”", toast: "Trưởng làng gật đầu.")));
            var chief = Dialogue("TruongLang_M05", "Trưởng làng", "M05 · Goblin trộm bánh", chiefAgain,
                Line("“Pim! Goblin trộm bánh của Bà Vú rồi! Nó chạy về phía tây làng. Cháu đuổi nó được không?”",
                    "Trưởng làng hỏi “Cháu đuổi nó được không?”.",
                    Card("YES", "“Cháu đi ngay”", next: 1)),
                Line("“Goblin không đứng yên cho cháu học đâu. Lúc nào bí quá, cứ ký xin giúp là có gợi ý.”",
                    "Trưởng làng dạy cách xin giúp: ký khi bí để mở gợi ý.",
                    Card("STUCK", "“Bác giúp cháu với”", fallback: "PLEASE",
                        toast: "Trưởng làng: “Giỏi! Đi đuổi con goblin đó đi!”")));
            Intro(chief, "CHƯƠNG 0", "Người đứng đầu Làng Khởi Đầu, lo cho cả làng.", "Rìa bắc · Làng Khởi Đầu");

            var herald = Dialogue("LeChonKeVi", "Quan chủ lễ", "M06 · Lời triệu về lâu đài", null,
                Line("“Lễ Chọn Kế Vị bắt đầu! Hoàng tử út Pim… hạng 50 trên 50. Chào các vị đi chứ?”", null,
                    Card("HELLO", "“Kính chào các vị”", toast: "Hạng 50/50 · Pim đứng chót bảng")));
            var mage = Dialogue("PhapSuLam", "Pháp sư Lam", "M07 · Ngôn Tay đầu tiên", null,
                Line("“Ta là Lam. Người ta bảo cháu không học nổi chữ nào… Chào ta xem.”", null,
                    Card("HELLO", "“Cháu chào thầy”", next: 1)),
                Line("“Học Viện dạy chữ cái bằng tay. Cháu muốn học chứ?”", null,
                    Card("YES", "“Cháu muốn ạ”", toast: "Pháp sư Lam: “Vào Học Viện, bắt đầu từ chữ O.”")));
            Intro(mage, "CHƯƠNG 1", "Thầy dạy chữ cái ở Học Viện, người đầu tiên tin Pim học được.", "Học Viện · Lâu Đài Bình Minh");

            var besieged = Dialogue("BaVu_BiVay", "Bà Vú", "M09 · Goblin vây Bà Vú", null,
                Line("“Pim! Goblin chặn đường bà rồi. Bí quá thì nhớ ký xin giúp nhé.”", null,
                    Card("STUCK", "“Bà chờ cháu”", fallback: "PLEASE", toast: "Bà Vú: “Giỏi! Giờ đuổi bọn goblin đi!”")));
            // Two lines because the recognizer listens for one kind at a time: words first (STUCK for the hint), then the
            // letter doors. T before A, so a door taught first does not give the answer away.
            var pairRoom = Dialogue("PhongCap_AT", "Phòng cặp dễ nhầm", "M10 · Hầm D1", null,
                Line("Trước phòng có bia đá: “Bí thì ký xin giúp để có gợi ý. Sẵn sàng thì ký OPEN.”", null,
                    new DialogueChoice { Sign = "STUCK", FallbackSign = "PLEASE", Meaning = "“Bí quá, giúp tôi với”", NextLine = 1, HintSign = "A", HintLevel = 3 },
                    Card("OPEN", "Vào phòng", next: 1)),
                Line("Hai cánh cửa khắc T và A. Trên tường: “Ngón cái dựng ngoài nắm tay mới là lối ra.”",
                    "Cửa khắc chữ cái. Học chữ trên cửa rồi chọn.",
                    Card("T", "Cửa T", next: 1, toast: "Cửa T đứng im. Sai cửa rồi!"),
                    Card("A", "Cửa A")));
            AssetDatabase.SaveAssets();
            return new Dictionary<string, DialogueAsset>
            {
                ["BaVu_M01"] = nanny, ["BaVu_Again"] = again, ["DanLang1"] = villager1, ["DanLang2"] = villager2,
                ["DanLang3"] = villager3, ["OngLao"] = oldMan, ["TruongLang_M05"] = chief, ["TruongLang_Again"] = chiefAgain,
                ["LeChonKeVi"] = herald, ["PhapSuLam"] = mage, ["BaVu_BiVay"] = besieged, ["PhongCap_AT"] = pairRoom,
            };
        }

        private static void Intro(DialogueAsset asset, string chapter, string description, string location)
        {
            if (!Rewrite && !string.IsNullOrEmpty(asset.IntroChapter)) return;
            asset.IntroChapter = chapter;
            asset.IntroDescription = description;
            asset.IntroLocation = location;
            EditorUtility.SetDirty(asset);
        }

        private static DialogueLine Line(string text, string teach, params DialogueChoice[] cards) =>
            new DialogueLine { Text = text, TeachContext = teach, Choices = cards.ToList() };

        private static DialogueChoice Card(string sign, string meaning, int next = -1, string fallback = null, string toast = null) =>
            new DialogueChoice { Sign = sign, FallbackSign = fallback, Meaning = meaning, NextLine = next, RewardToast = toast };

        private static DialogueAsset Dialogue(string file, string npc, string quest, DialogueAsset after, params DialogueLine[] lines)
        {
            string path = $"{Content}/Dialogue/{file}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(path);
            if (asset != null && !Rewrite) return asset;
            if (asset == null)
            {
                EnsureFolder($"{Content}/Dialogue");
                asset = ScriptableObject.CreateInstance<DialogueAsset>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.NpcName = npc;
            asset.QuestLabel = quest;
            asset.Lines = lines.ToList();
            asset.AfterFirstTime = after;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // ---- regions ----

        public static Dictionary<string, RegionDefinition> Regions()
        {
            var village = Region("lang-khoi-dau", "Làng Khởi Đầu", "Chương 0", "CHƯƠNG 0", 1,
                Point(AreaPointKind.Npc, "Bà Vú", "Nhà phía đông làng"),
                Point(AreaPointKind.Place, "Bảng chữ", "Trước nhà Bà Vú · B, C"),
                Point(AreaPointKind.Place, "Trạm Luyện Tập", "Nhà lính phía bắc"),
                Point(AreaPointKind.Place, "Đền Ghi Nhớ", "Lưu tiến trình"),
                Point(AreaPointKind.Npc, "Trưởng làng", "Rìa bắc làng"),
                Point(AreaPointKind.Chest, "Rương Ôn", "Hồi lại mỗi ngày"));
            var outskirts = Region("bia-lang", "Bìa Làng", "Chương 1 · cao nguyên phía tây", "CHƯƠNG 1", 2,
                Point(AreaPointKind.Guard, "Goblin", "Vây Bà Vú"),
                Point(AreaPointKind.Guard, "Goblin lang thang", "Quay lại mỗi ngày"));
            var castle = Region("lau-dai", "Lâu Đài Bình Minh", "Chương 1", "CHƯƠNG 1", 2,
                Point(AreaPointKind.Place, "Học Viện", "Dạy chữ O, F, H, P"),
                Point(AreaPointKind.Npc, "Pháp sư Lam", "Thầy dạy chữ cái"),
                Point(AreaPointKind.Npc, "Quan chủ lễ", "Lễ Chọn Kế Vị"));
            var antechamber = Region("tien-sanh-d1", "Tiền sảnh Hầm Rễ Cây", "Chương 0 · lối vào Hầm D1", "CHƯƠNG 0", 1,
                Point(AreaPointKind.Place, "Cửa rune", "Khắc chữ I"),
                Point(AreaPointKind.Place, "Hầm D1", "Cần lệnh của Pháp sư"));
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
                ["tien-sanh-d1"] = antechamber,
            };
        }

        private static RegionPoint Point(AreaPointKind kind, string name, string detail, bool hidden = false) =>
            new RegionPoint { Kind = kind, Name = name, Detail = detail, Hidden = hidden };

        private static RegionDefinition Region(string id, string name, string subtitle, string chapter, int level,
            params RegionPoint[] points)
        {
            string path = $"{Content}/Regions/{id}.asset";
            var region = AssetDatabase.LoadAssetAtPath<RegionDefinition>(path);
            if (region != null && !Rewrite) return region;
            if (region == null)
            {
                EnsureFolder($"{Content}/Regions");
                region = ScriptableObject.CreateInstance<RegionDefinition>();
                AssetDatabase.CreateAsset(region, path);
            }
            region.Id = id;
            region.Name = name;
            region.Subtitle = subtitle;
            region.Chapter = chapter;
            region.RecommendedLevel = level;
            region.Points = points.ToList();
            EditorUtility.SetDirty(region);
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
