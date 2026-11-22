using System.Linq;
using SignQuest.Game.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using L = SignQuest.Game.Editor.Chapter01Layout;

namespace SignQuest.Game.DemoTools.Editor
{
    /// <summary>
    /// The demo's scene presets (kịch bản "Save state": S0 = scene 1, S1 = scene 4, S2 = scene 5, S3 = scene 7, and the
    /// scenes between). Each asset is created only when missing, so presets tuned in the Inspector survive a rebuild.
    /// Recent strings: o = right, x = wrong (oldest first). Levels measured on the map with ElevationManager.TopLevel.
    /// </summary>
    public static class DemoPresetTable
    {
        [MenuItem("Tools/SignQuest/Demo/Build Presets")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(DemoSceneSetup.PresetsFolder)) AssetDatabase.CreateFolder("Assets/_GAME/DemoTools", "Presets");
            var s0 = Preset("C1_S0", null, new PresetData
            {
                Title = "S0 · Đầu M01", QuestId = "M01", SkipTutorials = false,
            });
            var m02 = Preset("C2_M02", s0, new PresetData
            {
                Title = "Sau M01", Level = 1, Exp = 40, Coins = 10, QuestId = "M02",
                Signs = { S("HELLO", "oooo", at: "Bà Vú"), S("YES", "oooo", at: "Bà Vú") },
                Flags = { "met:talk:ba-vu", "visited:lang-khoi-dau" },
                HasPosition = true, Position = L.Villager1 + new Vector3(-1.2f, 0f), ElevationLevel = 0,
            });
            var m03 = Preset("C3_M03", m02, new PresetData
            {
                Title = "Sau M02 · HELLO vừa sai", Level = 1, Exp = 70, Coins = 15, QuestId = "M03",
                Signs = { S("HELLO", "oooxxo", at: "Bà Vú"), S("NO", "oooo", at: "Người bán hàng") },
                Flags = { "met:talk:dan-lang-1", "met:talk:dan-lang-2" },
                HasPosition = true, Position = L.TrainingChest + new Vector3(1.2f, 0f), ElevationLevel = 0,
            });
            var s1 = Preset("C4_S1", m03, new PresetData
            {
                Title = "S1 · Sau M03", Level = 2, Exp = 20, Coins = 35, QuestId = "M04",
                Signs =
                {
                    S("HELLO", "oooxxoxo", at: "Bà Vú"), S("OPEN", "oooo", at: "Rương Tập Sự"),
                    S("THANK-YOU", "oooo", at: "Rương Tập Sự"),
                },
                Flags = { "done:open:ruong-tap-su" },
                HasPosition = true, Position = L.Guard + new Vector3(0f, -1.5f), ElevationLevel = 1,
            });
            var s2Data = new PresetData
            {
                Title = "S2 · Sau M05", Level = 2, Exp = 120, Coins = 60, Day = 1, QuestId = "M06",
                Flags = { "done:open:cong-lau-dai", "met:talk:le-chon-ke-vi", "met:talk:phap-su-lam", "visited:lau-dai" },
                HasPosition = true, Position = L.ShrineRespawn, ElevationLevel = L.ShrineRespawnLevel,
            };
            foreach (var g in new[] { "B", "C", "L", "I" }) s2Data.Signs.Add(S(g, "oooo", at: "Học Viện"));
            foreach (var g in new[] { "F", "H", "P", "A", "E", "T", "N" }) s2Data.Signs.Add(S(g, "ooooo"));
            var s2 = Preset("C5_S2", s1, s2Data);
            var m07 = Preset("C6_M07", s2, new PresetData
            {
                Title = "Đã lưu ở Đền", Level = 2, Exp = 130, Coins = 60, Day = 1, QuestId = "M07", RespawnId = "save:den-ghi-nho",
                HasPosition = true, Position = L.NannyBesieged + new Vector3(1.2f, 0f), ElevationLevel = 2,
            });
            var s3 = Preset("C7_S3", m07, new PresetData
            {
                Title = "S3 · Trước D1, thiếu 1 Lv", Level = 3, Exp = 40, Coins = 95, Day = 2, QuestId = "M08",
                RespawnId = "save:den-ghi-nho",
                Signs =
                {
                    new PresetSign { Glyph = "STUCK", Fallback = "PLEASE", Recent = "oooo", LastDay = 1, LearnedAt = "Bà Vú" },
                    S("B", "oooooo", lastDay: 1, at: "Học Viện"),
                    new PresetSign { Glyph = "O", Recent = "oooxxo", ConfusedWith = "C", LastDay = 1, LastScore = 85, LearnedAt = "Goblin" },
                    S("L", "oooooooo", lastDay: 1, at: "Học Viện"),
                },
                Flags =
                {
                    "met:talk:ba-vu-bi-vay", "done:defeat:goblin-1", "done:defeat:goblin-2", "visited:bia-lang",
                    "done:open:ruong-on-1:day2", "done:open:ruong-on-2:day2", "done:open:ruong-on-3:day2",
                },
                HasPosition = true, Position = L.LetterChest + new Vector3(1.2f, 0f), ElevationLevel = 0,
            });
            var d1 = Preset("C8_D1", s3, new PresetData
            {
                Title = "Trước cửa hầm D1", Level = 3, Exp = 40, Coins = 105, Day = 2, QuestId = "M08", RespawnId = "save:den-ghi-nho",
                Flags = { "done:open:ruong-chu" },
                HasPosition = true, Position = L.DungeonDoor + new Vector3(1.2f, 0f), ElevationLevel = 0,
            });
            Preset("C9_So", d1, new PresetData
            {
                Title = "Sau Ấn Đất · mở Sổ", Level = 4, Exp = 140, Coins = 205, Day = 2, QuestId = "M08", QuestStep = 4,
                RespawnId = "save:den-ghi-nho",
                Signs =
                {
                    S("F", "oooooo", lastDay: 2), S("A", "oooooo", lastDay: 2), S("T", "ooooxo", lastDay: 2),
                    new PresetSign { Glyph = "O", Recent = "oxoooxoooo", OlderCorrect = 3, ConfusedWith = "C", LastDay = 2, LastScore = 85, LearnedAt = "Goblin" },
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
            var preset = AssetDatabase.LoadAssetAtPath<SavePreset>(path);
            if (preset != null) return preset;
            preset = ScriptableObject.CreateInstance<SavePreset>();
            preset.Base = basePreset;
            preset.Data = data;
            AssetDatabase.CreateAsset(preset, path);
            Debug.Log($"[Demo] Preset written: {path}");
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
