using System.IO;
using System.Linq;
using SignQuest.UI;
using SignQuest.UI.Editor;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static SignQuest.UI.Editor.UIBuilder;
using L = SignQuest.Game.Editor.Chapter01Layout;

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// Tools/SignQuest/Build Chapter 0–1 Content: the chapter's assets (<see cref="Chapter01Assets"/>) and the content
    /// scene with its regions and interactables, placed on Map.unity (<see cref="Chapter01Layout"/>). Objects that
    /// already exist are left alone (only missing ones are added), so positions tuned by hand survive a rebuild;
    /// layout upgrades run once, tracked by <see cref="ContentVersion"/>.
    /// </summary>
    public static class Chapter01ContentBuilder
    {
        public const string ScenePath = "Assets/_GAME/Scenes/Chapter01_Content.unity";
        private const int LayoutVersion = 2;

        private const string NannyPrefab = "Assets/_GAME/Prefabs/NPC/Gwen.prefab";
        private const string Villager1Prefab = "Assets/_GAME/Prefabs/NPC/Maokai.prefab";
        private const string Villager2Prefab = "Assets/_GAME/Prefabs/NPC/Ryze.prefab";
        private const string GoblinPrefab = "Assets/HeroEditor4D/FantasyHeroes/Prefabs/Goblin.prefab";
        private const string HumanPrefab = "Assets/HeroEditor4D/FantasyHeroes/Prefabs/Human.prefab";
        private const string Rocks = "Assets/Tiny Swords/Terrain/Decorations/Rocks/";
        private const string GoldStones = "Assets/Tiny Swords/Pawn and Resources/Gold/Gold Stones/";

        [MenuItem("Tools/SignQuest/Build Chapter 0–1 Content")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Chapter01Assets.Dialogues();
            Chapter01Assets.Quests();
            Chapter01Assets.Regions();

            bool exists = File.Exists(ScenePath);
            var scene = exists
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Assets loaded after NewScene/OpenScene (they unload unused assets).
            var dialogues = Chapter01Assets.Dialogues();
            var regions = Chapter01Assets.Regions();
            var chest = TinyArt.ChestClosed.Sprite;

            var world = Root(scene, "Chapter01");
            var version = world.GetComponent<ContentVersion>() ?? world.gameObject.AddComponent<ContentVersion>();
            if (!exists) version.Version = LayoutVersion;

            BuildRegions(world, regions);
            BuildVillage(world, dialogues, chest);
            BuildCastle(world, dialogues);
            BuildOutskirts(world, dialogues);
            BuildIsland(world, chest);
            BuildDungeon(world, dialogues, chest);
            Upgrade(world, version);
            BuildLabels(world);

            EditorUtility.SetDirty(world.gameObject);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Game] Content scene {(exists ? "updated" : "written")}: {ScenePath} (layout v{version.Version})");
        }

        // ---- layout upgrades (once each) ----

        private static void Upgrade(Transform world, ContentVersion version)
        {
            if (version.Version < 2)
            {
                // v2: the demo's goblin becomes M07's first goblin, at the outskirts (unless Tân already moved it).
                var goblin = world.Find("Goblin1");
                var spot = goblin != null ? goblin.GetComponent<MonsterSpot>() : null;
                if (spot != null)
                {
                    spot.Setup("Goblin", "Đánh Goblin", "defeat:goblin-1", 2f, "M07", 1);
                    spot.SetupFight(new[] { "B" }, new string[0], "bìa làng");
                    if (Vector2.Distance(goblin.position, L.OldGoblin) < 0.05f) goblin.position = L.Goblin1;
                    EditorUtility.SetDirty(spot);
                    Debug.Log($"[Game] Upgrade v2: Goblin1 → M07 at {goblin.position}");
                }
                version.Version = 2;
                EditorUtility.SetDirty(version);
            }
        }

        // ---- regions ----

        private static void BuildRegions(Transform world, System.Collections.Generic.Dictionary<string, RegionDefinition> regions)
        {
            var root = Child(world, "Regions");
            Area(root, regions["lang-khoi-dau"], L.Village);
            Area(root, regions["bia-lang"], L.Outskirts);
            Area(root, regions["lau-dai"], L.Castle);
            Area(root, regions["dao-nho"], L.Island);
            Area(root, regions["ham-d1"], L.Dungeon);
        }

        private static void Area(Transform parent, RegionDefinition region, Rect box)
        {
            string name = "Area_" + region.Id;
            if (!Missing(parent, name)) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<AreaTrigger>().Setup(region, box);
        }

        // ---- Làng Khởi Đầu ----

        private static void BuildVillage(Transform world, System.Collections.Generic.Dictionary<string, DialogueAsset> dialogues, Sprite chest)
        {
            if (Missing(world, "BaVu"))
            {
                var spot = Character(NannyPrefab, world, "BaVu", L.Nanny).AddComponent<NpcSpot>();
                spot.Setup("Bà Vú", "Nói chuyện với Bà Vú", "talk:ba-vu");
                spot.Dialogue = dialogues["BaVu_M01"];
            }
            if (Missing(world, "DanLang1"))
            {
                var spot = Character(Villager1Prefab, world, "DanLang1", L.Villager1).AddComponent<NpcSpot>();
                spot.Setup("Dân làng", "Chào dân làng", "talk:dan-lang-1", 1.6f, "M02");
                spot.Dialogue = dialogues["DanLang1"];
            }
            if (Missing(world, "DanLang2"))
            {
                var spot = Character(Villager2Prefab, world, "DanLang2", L.Villager2).AddComponent<NpcSpot>();
                spot.Setup("Người bán hàng", "Nói chuyện", "talk:dan-lang-2", 1.6f, "M02", 1);
                spot.Dialogue = dialogues["DanLang2"];
            }
            if (Missing(world, "RuongTapSu"))
            {
                var spot = Prop(world, "RuongTapSu", chest, L.TrainingChest, 0.6f).AddComponent<ChestSpot>();
                spot.Setup("Rương Tập Sự", "Mở Rương Tập Sự", "open:ruong-tap-su", 1.5f, "M03");
                spot.SetupLock(ChestLock.Fixed, "OPEN", null, "THANK-YOU", chest, "bờ hồ · Làng Khởi Đầu");
            }
            if (Missing(world, "TramLuyenTap"))
            {
                var go = new GameObject("TramLuyenTap");
                go.transform.SetParent(world, false);
                go.transform.position = L.Station;
                go.AddComponent<StationSpot>().Setup("Trạm Luyện Tập", "Vào Trạm Luyện Tập", "station:done", 1.8f);
            }
            if (Missing(world, "DenGhiNho"))
            {
                var go = Prop(world, "DenGhiNho", LoadSprite(GoldStones + "Gold Stone 6.png"), L.Shrine, 1f);
                var respawn = new GameObject("Respawn").transform;
                respawn.SetParent(go.transform, false);
                respawn.position = L.ShrineRespawn;
                var spot = go.AddComponent<ShrineSpot>();
                spot.Setup("Đền Ghi Nhớ", "Kích hoạt Đền Ghi Nhớ", "save:den-ghi-nho", 1.6f, "M06");
                spot.SetupShrine("C", respawn, L.ShrineRespawnLevel, "Làng Khởi Đầu");
            }
            if (Missing(world, "RuongChu"))
            {
                var spot = Prop(world, "RuongChu", chest, L.LetterChest, 0.6f).AddComponent<ChestSpot>();
                spot.Setup("Rương Chữ", "Mở Rương Chữ", "open:ruong-chu", 1.5f, "M07");
                spot.SetupLock(ChestLock.Letter, null, null, null, chest, "Làng Khởi Đầu");
            }
            for (int i = 0; i < L.ReviewChests.Length; i++)
            {
                string name = "RuongOn" + (i + 1);
                if (!Missing(world, name)) continue;
                var spot = Prop(world, name, chest, L.ReviewChests[i], 0.55f).AddComponent<ChestSpot>();
                spot.Setup("Rương Ôn", "Mở Rương Ôn", "open:ruong-on-" + (i + 1), 1.2f, "M07");
                spot.SetupLock(ChestLock.Review, null, null, null, chest, "hồi lại mỗi ngày · Làng Khởi Đầu", i);
                spot.SetupReward(5, 3);
            }
            if (Missing(world, "CuaHam"))
            {
                var go = Prop(world, "CuaHam", LoadSprite(Rocks + "Rock4.png"), L.DungeonDoor, 1f);
                var target = Point(world, "D1_Arrival", L.DungeonArrival);
                var spot = go.AddComponent<DungeonGateSpot>();
                spot.Setup("Cửa hầm D1", "Vào Hầm D1", "enter:d1", 1.6f, "M08");
                spot.SetupGate(true, "D1 · Hầm Rễ Cây", "M08 · Thử thách thứ nhất", 4, "100 coin · 300 EXP", "Ấn Đất",
                    "F, OPEN, A/T", target, L.DungeonArrivalLevel);
            }
        }

        // ---- Lâu Đài Bình Minh ----

        private static void BuildCastle(Transform world, System.Collections.Generic.Dictionary<string, DialogueAsset> dialogues)
        {
            if (Missing(world, "LinhGac"))
            {
                var spot = Character(HumanPrefab, world, "LinhGac", L.Guard).AddComponent<GateSpot>();
                spot.Setup("Lính gác", "Nói chuyện với lính gác", "open:cong-lau-dai", 1.8f);
                spot.SetupGate(new[] { "OPEN" }, null, "M04", 0,
                    "Lính gác: “Lâu đài không mở cho người lạ. Xong việc ở làng đã nhé.”", "cổng Lâu Đài Bình Minh");
            }
            if (Missing(world, "QuanChuLe"))
            {
                var spot = Character(Villager1Prefab, world, "QuanChuLe", L.Herald).AddComponent<NpcSpot>();
                spot.Setup("Quan chủ lễ", "Dự Lễ Chọn Kế Vị", "talk:le-chon-ke-vi", 1.6f, "M04", 1);
                spot.Dialogue = dialogues["LeChonKeVi"];
            }
            if (Missing(world, "PhapSuLam"))
            {
                var spot = Character(Villager2Prefab, world, "PhapSuLam", L.Mage).AddComponent<NpcSpot>();
                spot.Setup("Pháp sư Lam", "Nói chuyện với Pháp sư Lam", "talk:phap-su-lam", 1.6f, "M05");
                spot.Dialogue = dialogues["PhapSuLam"];
            }
            if (Missing(world, "HocVien"))
            {
                var go = new GameObject("HocVien");
                go.transform.SetParent(world, false);
                go.transform.position = L.Academy;
                var spot = go.AddComponent<AcademySpot>();
                spot.Setup("Học Viện", "Vào Học Viện", "academy:hoc-vien", 1.6f, "M05", 1);
                spot.SetupAcademy(new[] { "B", "C", "L", "I" }, "HỌC VIỆN · LÂU ĐÀI BÌNH MINH", "Pháp sư Lam");
            }
        }

        // ---- Bìa Làng ----

        private static void BuildOutskirts(Transform world, System.Collections.Generic.Dictionary<string, DialogueAsset> dialogues)
        {
            if (Missing(world, "BaVuBiVay"))
            {
                var spot = Character(NannyPrefab, world, "BaVuBiVay", L.NannyBesieged).AddComponent<NpcSpot>();
                spot.Setup("Bà Vú", "Giúp Bà Vú", "talk:ba-vu-bi-vay", 1.6f, "M07");
                spot.Dialogue = dialogues["BaVu_BiVay"];
            }
            Goblin(world, "Goblin1", L.Goblin1, "Goblin", "defeat:goblin-1", "M07", 1, new[] { "B" }, new string[0], false, "bìa làng");
            Goblin(world, "Goblin2", L.Goblin2, "Goblin", "defeat:goblin-2", "M07", 2, new[] { "O" }, new[] { "C" }, false, "bìa làng");
            Goblin(world, "GoblinLangThang", L.WanderingGoblin, "Goblin lang thang", "defeat:goblin-lang-thang", "M07", 0,
                new string[0], new[] { "F", "H", "P" }, true, "bìa làng");
        }

        private static void Goblin(Transform world, string name, Vector3 at, string display, string eventId, string fromQuest,
            int fromStep, string[] fixedSigns, string[] pool, bool daily, string sub)
        {
            if (!Missing(world, name)) return;
            var goblin = Character(GoblinPrefab, world, name, at);
            goblin.transform.localScale = Vector3.one * 0.75f; // as the NPC prefabs
            var spot = goblin.AddComponent<MonsterSpot>();
            spot.Setup(display, "Đánh " + display, eventId, 2f, fromQuest, fromStep);
            spot.SetupFight(fixedSigns, pool, sub);
            spot.RespawnDaily = daily;
        }

        // ---- Đảo Nhỏ ----

        private static void BuildIsland(Transform world, Sprite chest)
        {
            if (!Missing(world, "RuongAn")) return;
            var spot = Prop(world, "RuongAn", chest, L.HiddenChest, 0.6f).AddComponent<ChestSpot>();
            spot.Setup("Rương ẩn", "Mở rương ẩn", "open:ruong-an", 1.5f, "M05");
            spot.SetupLock(ChestLock.Letter, null, null, null, chest, "Đảo Nhỏ");
            spot.SetupReward(20, 15);
        }

        // ---- Hầm D1 ----

        private static void BuildDungeon(Transform world, System.Collections.Generic.Dictionary<string, DialogueAsset> dialogues, Sprite chest)
        {
            if (Missing(world, "CongVeLang"))
            {
                var go = Prop(world, "CongVeLang", LoadSprite(GoldStones + "Gold Stone 2.png"), L.WayBack, 1f);
                var target = Point(world, "VeLang_Arrival", L.BackFromDungeon);
                var spot = go.AddComponent<DungeonGateSpot>();
                spot.Setup("Làng Khởi Đầu", "Về làng", "exit:d1", 1.4f, "M08", 1);
                spot.SetupGate(false, null, null, 0, null, null, null, target, L.BackFromDungeonLevel);
            }
            if (Missing(world, "CuaRune"))
            {
                var rock = LoadSprite(Rocks + "Rock3.png");
                var spot = Prop(world, "CuaRune", rock, L.RuneDoor, 1.2f).AddComponent<DoorSpot>();
                spot.Setup("Cửa rune", "Mở cửa rune", "open:cua-rune", 1.6f, "M08", 1);
                spot.SetupDoor(DoorMode.Sequence, new[] { "F", "OPEN" }, null, rock, "cửa khắc chữ F · Hầm D1");
            }
            if (Missing(world, "PhongCapAT"))
            {
                var rock = LoadSprite(Rocks + "Rock2.png");
                var spot = Prop(world, "PhongCapAT", rock, L.PairRoom, 1.2f).AddComponent<DoorSpot>();
                spot.Setup("Phòng cặp dễ nhầm", "Chọn cửa", "open:phong-cap-at", 1.6f, "M08", 2);
                spot.SetupDoor(DoorMode.Choices, null, dialogues["PhongCap_AT"], rock, "Hầm D1");
            }
            if (Missing(world, "AnDat"))
            {
                var spot = Prop(world, "AnDat", chest, L.EarthSeal, 0.7f).AddComponent<ChestSpot>();
                spot.Setup("Ấn Đất", "Nhận Ấn Đất", "seal:an-dat", 1.5f, "M08", 3);
                spot.SetupLock(ChestLock.Fixed, "OPEN", null, "THANK-YOU", chest, "phần thưởng Hầm D1");
                spot.SetupReward(300, 100);
            }
            if (Missing(world, "BoRe"))
            {
                var bug = Character(GoblinPrefab, world, "BoRe", L.RootBug);
                bug.transform.localScale = Vector3.one * 0.65f;
                var spot = bug.AddComponent<MonsterSpot>();
                spot.Setup("Bọ rễ", "Đánh Bọ rễ", "defeat:bo-re", 2f, "M08", 1);
                spot.SetupFight(new string[0], new[] { "E", "N" }, "Hầm D1");
                spot.RespawnDaily = true;
            }
        }

        // ---- helpers ----

        private static Transform Root(Scene scene, string name)
        {
            var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
            return existing != null ? existing.transform : new GameObject(name).transform;
        }

        private static Transform Child(Transform parent, string name)
        {
            var found = parent.Find(name);
            if (found != null) return found;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static bool Missing(Transform root, string child) => root.Find(child) == null;

        private static Transform Point(Transform world, string name, Vector3 at)
        {
            var points = Child(world, "Points");
            var found = points.Find(name);
            if (found != null) return found;
            var go = new GameObject(name);
            go.transform.SetParent(points, false);
            go.transform.position = at;
            return go.transform;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if (sprite == null) Debug.LogWarning("[Game] Missing sprite " + path);
            return sprite;
        }

        private static GameObject Prop(Transform parent, string name, Sprite sprite, Vector3 at, float scale)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * scale;
            go.GetComponent<SpriteRenderer>().sprite = sprite;
            return go;
        }

        private static GameObject Character(string prefabPath, Transform parent, string name, Vector3 at)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var go = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent) : new GameObject();
            if (prefab == null) Debug.LogWarning("[Game] Missing prefab " + prefabPath);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            FaceDown(go);
            return go;
        }

        /// <summary>HeroEditor characters show four directions until one is set (Character4D is in Assembly-CSharp).</summary>
        private static void FaceDown(GameObject character)
        {
            foreach (var c in character.GetComponents<Component>())
            {
                var method = c != null && c.GetType().Name == "Character4D" ? c.GetType().GetMethod("SetDirection") : null;
                if (method == null) continue;
                method.Invoke(c, new object[] { Vector2.down });
                EditorUtility.SetDirty(c);
                return;
            }
        }

        /// <summary>World labels on an overlay canvas below the HUD: "TRẠM LUYỆN TẬP" over the barracks, and the rest.</summary>
        private static void BuildLabels(Transform world)
        {
            var canvasTransform = world.Find("Labels");
            if (canvasTransform == null)
            {
                var canvasGo = new GameObject("Labels", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
                canvasGo.transform.SetParent(world, false);
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = -10;
                var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                canvasTransform = canvasGo.transform;
            }
            Label(canvasTransform, "StationSign", "TRẠM LUYỆN TẬP", L.StationSign);
            Label(canvasTransform, "AcademySign", "HỌC VIỆN", L.AcademySign);
            Label(canvasTransform, "ShrineSign", "ĐỀN GHI NHỚ", L.ShrineSign);
            Label(canvasTransform, "DungeonSign", "HẦM D1", L.DungeonDoorSign);
        }

        private static void Label(Transform canvas, string name, string text, Vector3 at)
        {
            if (canvas.Find(name) != null) return;
            var ribbon = SmallRibbon(canvas, name, 0.45f, 6f, TinyArt.SmallRibbonYellow);
            var rt = Rect(ribbon);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            Outlined(NoWrap(Text(ribbon.transform, "Text", text, 12f, ThemeFont.Body, 800, ThemeToken.White,
                TextAlignmentOptions.Center)));
            var label = ribbon.AddComponent<WorldLabel>();
            var so = new SerializedObject(label);
            so.FindProperty("worldPosition").vector3Value = at;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
