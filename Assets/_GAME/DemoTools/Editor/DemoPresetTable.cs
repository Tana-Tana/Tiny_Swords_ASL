using System.Linq;
using SignQuest.Game.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using L = SignQuest.Game.Editor.Chapter01Layout;

namespace SignQuest.Game.DemoTools.Editor
{
    /// <summary>
    /// The demo's scene presets, one per step of the 14-minute demo (tab 3 of the game script): scenes 1–6 walk Chapter 0
    /// in the village, 7 the castle, 8 the dungeon door, 9 the Sign Book. Building rewrites every preset (hand edits are
    /// lost); file names are kept so the Game scene's DemoDirector keeps pointing at them.
    /// Recent strings: o = right, x = wrong (oldest first). Levels measured on the map with ElevationManager.TopLevel.
    /// </summary>
    public static class DemoPresetTable
    {
        [MenuItem("Tools/SignQuest/Demo/Build Presets")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(DemoSceneSetup.PresetsFolder)) AssetDatabase.CreateFolder("Assets/_GAME/DemoTools", "Presets");
            // Chương 0 (village tutorial M01–M05), then a jump to each later area, as in tab 3 of the game script.
            var s0 = Preset("C1_S0", null, new PresetData
            {
                Title = "Cảnh 1 · Đầu M01 (T0 kiểm tra camera)", QuestId = "M01", SkipTutorials = false,
            });
            var m02 = Preset("C2_M02", s0, new PresetData
            {
                Title = "Cảnh 2 · Sau M01: HELLO, YES", Level = 1, Exp = 20, Coins = 10, QuestId = "M02",
                Signs = { S("HELLO", "oooo", at: "Bà Vú"), new PresetSign { Glyph = "HUNGRY", Fallback = "YES", Recent = "oooo", LearnedAt = "Bà Vú" } },
                Flags = { "done:camera:ok", "met:talk:ba-vu", "visited:lang-khoi-dau" },
                HasPosition = true, Position = L.Villager1 + new Vector3(-1.2f, 0f), ElevationLevel = 0,
            });
            var m03 = Preset("C3_M03", m02, new PresetData
            {
                Title = "Cảnh 3 · Sau M02: + NO, HELLO vừa sai", Level = 1, Exp = 60, Coins = 30, QuestId = "M03",
                Signs = { S("HELLO", "oooxxo", at: "Bà Vú"), S("NO", "oooo", at: "Người bán cá") },
                Flags = { "met:talk:dan-lang-1", "met:talk:dan-lang-2", "met:talk:dan-lang-3", "met:talk:ong-lao" },
                HasPosition = true, Position = L.AlphabetBoard + new Vector3(1.2f, 0f), ElevationLevel = 0,
            });
            var m04 = Preset("C4_S1", m03, new PresetData
            {
                Title = "Cảnh 4 · Sau M03: bảng chữ, 2 rương", Level = 2, Exp = 40, Coins = 80, QuestId = "M04",
                Signs =
                {
                    S("B", "oooo", at: "Bảng chữ của Bà Vú"), S("C", "oooo", at: "Bảng chữ của Bà Vú"),
                    S("OPEN", "oooo", at: "Rương Tập Sự"), S("THANK-YOU", "oooo", at: "Rương Tập Sự"), S("L", "oooo", at: "Rương Chữ"),
                },
                Flags = { "done:open:ruong-tap-su", "done:open:ruong-chu" },
                HasPosition = true, Position = L.Station + new Vector3(0f, -1.5f), ElevationLevel = 0,
            });
            var m05 = Preset("C5_S2", m04, new PresetData
            {
                Title = "Cảnh 5 · Sau M04: đã luyện ở Trạm", Level = 2, Exp = 90, Coins = 110, QuestId = "M05",
                HasPosition = true, Position = L.Chief + new Vector3(1.2f, 0f), ElevationLevel = 0,
            });
            var shrine = Preset("C6_M07", m05, new PresetData
            {
                Title = "Cảnh 6 · Trước Đền làng: goblin lạc, cửa rune I", Level = 3, Exp = 10, Coins = 120, QuestId = "M05", QuestStep = 3,
                Signs =
                {
                    new PresetSign { Glyph = "STUCK", Fallback = "PLEASE", Recent = "oooo", LearnedAt = "Trưởng làng" },
                    S("B", "oooooo", at: "Bảng chữ của Bà Vú"), S("I", "oooo", at: "Tiền sảnh Hầm Rễ Cây"),
                },
                Flags = { "met:talk:truong-lang", "done:defeat:goblin-lac", "done:open:cua-rune-tien-sanh" },
                HasPosition = true, Position = L.ShrineRespawn, ElevationLevel = L.ShrineRespawnLevel,
            });
            var academy = Preset("C7_S3", shrine, new PresetData
            {
                Title = "Cảnh 7 · Khu 2: lâu đài, trước Học Viện (M07)", Level = 3, Exp = 90, Coins = 190, Day = 1, QuestId = "M07",
                RespawnId = "save:den-ghi-nho",
                Flags = { "done:save:den-ghi-nho", "done:open:cong-lau-dai", "met:talk:le-chon-ke-vi", "visited:lau-dai" },
                HasPosition = true, Position = L.Guard + new Vector3(0f, -1.5f), ElevationLevel = 1,
            });
            var d1 = Preset("C8_D1", academy, new PresetData
            {
                Title = "Cảnh 8 · Khu 3: trước Hầm D1, thiếu 1 Lv (M10)", Level = 3, Exp = 60, Coins = 260, Day = 2, QuestId = "M10",
                RespawnId = "save:den-ghi-nho",
                Signs =
                {
                    S("HELLO", "oooxxoxo", lastDay: 1, at: "Bà Vú"),
                    new PresetSign { Glyph = "O", Recent = "oooxxo", ConfusedWith = "C", LastDay = 1, LastScore = 85, LearnedAt = "Học Viện" },
                    S("F", "oooooo", lastDay: 1, at: "Học Viện"), S("H", "ooooo", lastDay: 1, at: "Học Viện"),
                    S("P", "ooooo", lastDay: 1, at: "Học Viện"),
                },
                Flags =
                {
                    "met:talk:phap-su-lam", "met:talk:ba-vu-bi-vay", "done:defeat:goblin-1", "done:defeat:goblin-2", "visited:bia-lang",
                    "done:open:ruong-on-1:day2", "done:open:ruong-on-2:day2", "done:open:ruong-on-3:day2",
                },
                HasPosition = true, Position = L.BackFromDungeon, ElevationLevel = L.BackFromDungeonLevel,
            });
            Preset("C9_So", d1, new PresetData
            {
                Title = "Cảnh 9 · Sau Ấn Đất · mở Sổ", Level = 4, Exp = 160, Coins = 360, Day = 2, QuestId = "M10", QuestStep = 4,
                RespawnId = "save:den-ghi-nho",
                Signs =
                {
                    S("A", "oooooo", lastDay: 2), S("T", "ooooxo", lastDay: 2),
                    new PresetSign { Glyph = "O", Recent = "oxoooxoooo", OlderCorrect = 3, ConfusedWith = "C", LastDay = 2, LastScore = 85, LearnedAt = "Học Viện" },
                },
                Flags = { "done:enter:d1", "done:open:cua-rune", "done:open:phong-cap-at", "done:seal:an-dat", "visited:ham-d1" },
                HasPosition = true, Position = L.DungeonArrival, ElevationLevel = L.DungeonArrivalLevel,
            });
            AssetDatabase.SaveAssets();
            AssignToOpenGameScene();
        }

        private static PresetSign S(string glyph, string recent, int lastDay = 0, string at = null) =>
            new PresetSign { Glyph = glyph, Recent = recent, LastDay = lastDay, LearnedAt = at };

        private static SavePreset Preset(string file, SavePreset basePreset, PresetData data)
        {
            string path = $"{DemoSceneSetup.PresetsFolder}/{file}.asset";
            // Rewritten every time: the quest order changed with the Chapter 0 rework. The file (and its GUID, which the
            // DemoDirector in Game.unity points at) is kept.
            var preset = AssetDatabase.LoadAssetAtPath<SavePreset>(path);
            bool created = preset == null;
            if (created) preset = ScriptableObject.CreateInstance<SavePreset>();
            preset.Base = basePreset;
            preset.Data = data;
            if (created) AssetDatabase.CreateAsset(preset, path);
            else EditorUtility.SetDirty(preset);
            Debug.Log($"[Demo] Preset {(created ? "written" : "updated")}: {path} · {data.Title}");
            return preset;
        }

        /// <summary>When Game.unity is open, fills its DemoDirector's scene slots and saves the scene.</summary>
        private static void AssignToOpenGameScene()
        {
            var scene = EditorSceneManager.GetSceneByPath(GameSceneBuilder.ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) return;
            var director = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<DemoDirector>(true)).FirstOrDefault(d => d != null);
            if (director == null) return;
            DemoSceneSetup.AssignPresets(director);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Demo] Presets assigned to the DemoDirector of " + GameSceneBuilder.ScenePath);
        }
    }
}
