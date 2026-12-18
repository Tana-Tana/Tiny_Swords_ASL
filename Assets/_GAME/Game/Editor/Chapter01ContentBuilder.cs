using System;
using System.Collections.Generic;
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
    /// already exist keep their position (only missing ones are added), so positions tuned by hand survive a rebuild.
    /// Each object's settings (quest step, signs, rewards) are written when it is created and once more by each layout
    /// upgrade, tracked by <see cref="ContentVersion"/>; v3 is the Chapter 0 rework (village tutorial M01–M05).
    /// </summary>
    public static class Chapter01ContentBuilder
    {
        public const string ScenePath = "Assets/_GAME/Scenes/Chapter01_Content.unity";
        private const int LayoutVersion = 3;

        private const string NannyPrefab = "Assets/_GAME/Prefabs/NPC/Gwen.prefab";
        private const string Villager1Prefab = "Assets/_GAME/Prefabs/NPC/Maokai.prefab";
        private const string Villager2Prefab = "Assets/_GAME/Prefabs/NPC/Ryze.prefab";
        private const string GoblinPrefab = "Assets/HeroEditor4D/FantasyHeroes/Prefabs/Goblin.prefab";
        private const string HumanPrefab = "Assets/HeroEditor4D/FantasyHeroes/Prefabs/Human.prefab";
        private const string Rocks = "Assets/Tiny Swords/Terrain/Decorations/Rocks/";
        private const string GoldStones = "Assets/Tiny Swords/Pawn and Resources/Gold/Gold Stones/";
        private const string WoodPile = "Assets/Tiny Swords/Pawn and Resources/Wood/Wood Resource/Wood Resource.png";

        /// <summary>This build rewrites every object's settings (new scene, or a layout upgrade).</summary>
        private static bool _configureAll;

        [MenuItem("Tools/SignQuest/Build Chapter 0–1 Content")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bool exists = File.Exists(ScenePath);
            var scene = exists
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = Root(scene, "Chapter01");
            var version = world.GetComponent<ContentVersion>() ?? world.gameObject.AddComponent<ContentVersion>();
            int from = exists ? version.Version : 0;

            // Assets after NewScene/OpenScene (they unload unused assets). Below v3 the old quest order is in the asset
            // files: rewrite them from code once.
            Chapter01Assets.Rewrite = from < 3;
            Dictionary<string, DialogueAsset> dialogues;
            Dictionary<string, RegionDefinition> regions;
            try
            {
                dialogues = Chapter01Assets.Dialogues();
                Chapter01Assets.Quests();
                regions = Chapter01Assets.Regions();
            }
            finally
            {
                Chapter01Assets.Rewrite = false;
            }
            if (from < 3) Chapter01Assets.DeleteRetired();
            var chest = TinyArt.ChestClosed.Sprite;

            if (from < 2) UpgradeV2(world);
            _configureAll = from < LayoutVersion;
            try
            {
                BuildRegions(world, regions);
                BuildVillage(world, dialogues, chest);
                BuildCastle(world, dialogues);
                BuildOutskirts(world, dialogues);
                BuildIsland(world, chest);
                BuildDungeon(world, dialogues, chest);
                BuildLabels(world);
                Chapter01Visuals.Apply(world);
            }
            finally
            {
                _configureAll = false;
            }
            if (from < LayoutVersion) Debug.Log($"[Game] Content upgraded v{from} → v{LayoutVersion}: every object reconfigured");
            version.Version = LayoutVersion;
            EditorUtility.SetDirty(version);

            EditorUtility.SetDirty(world.gameObject);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Game] Content scene {(exists ? "updated" : "written")}: {ScenePath} (layout v{version.Version}). " +
                      "Rebuild Game.unity (Tools/SignQuest/Build Game Scene) so it lists the new quests.");
        }

        // ---- layout upgrades (once each) ----

        /// <summary>v2: the demo's goblin moved to the outskirts (unless Tân already moved it); v3 then sets it up for M09.</summary>
        private static void UpgradeV2(Transform world)
        {
            var goblin = world.Find("Goblin1");
            if (goblin != null && Vector2.Distance(goblin.position, L.OldGoblin) < 0.05f)
            {
                goblin.position = L.Goblin1;
                Debug.Log($"[Game] Upgrade v2: Goblin1 moved to {goblin.position}");
            }
        }

        // ---- regions ----

        private static void BuildRegions(Transform world, Dictionary<string, RegionDefinition> regions)
        {
            var root = Child(world, "Regions");
            Area(root, regions["lang-khoi-dau"], L.Village);
            Area(root, regions["bia-lang"], L.Outskirts);
            Area(root, regions["lau-dai"], L.Castle);
            Area(root, regions["dao-nho"], L.Island);
            Area(root, regions["ham-d1"], L.Dungeon);
            Area(root, regions["tien-sanh-d1"], L.Antechamber);
        }

        private static void Area(Transform parent, RegionDefinition region, Rect box)
        {
            // The box follows Chapter01Layout every build (regions grow with the content placed on the map).
            string name = "Area_" + region.Id;
            var t = parent.Find(name);
            if (t == null)
            {
                t = new GameObject(name).transform;
                t.SetParent(parent, false);
            }
            var area = t.GetComponent<AreaTrigger>() ?? t.gameObject.AddComponent<AreaTrigger>();
            area.Setup(region, box);
            EditorUtility.SetDirty(area);
        }

        // ---- Làng Khởi Đầu: Chương 0, M01–M05 ----

        private static void BuildVillage(Transform world, Dictionary<string, DialogueAsset> dialogues, Sprite chest)
        {
            // M01 · T1–T3: always on the map (Pim wakes up next to her).
            Spot<NpcSpot>(world, "BaVu", () => Character(NannyPrefab, world, "BaVu", L.Nanny), s =>
            {
                s.Setup("Bà Vú", "Nói chuyện với Bà Vú", "talk:ba-vu");
                s.Dialogue = dialogues["BaVu_M01"];
            });
            // M02 · T4: three villagers who do not understand, then the old man who teaches hints.
            Npc(world, "DanLang1", Villager1Prefab, L.Villager1, "Dân làng", "Chào dân làng", "talk:dan-lang-1", "M02", 0, dialogues["DanLang1"]);
            Npc(world, "DanLang2", Villager2Prefab, L.Villager2, "Người bán cá", "Nói chuyện", "talk:dan-lang-2", "M02", 1, dialogues["DanLang2"]);
            Npc(world, "DanLang3", Villager1Prefab, L.Villager3, "Dân làng", "Chào dân làng", "talk:dan-lang-3", "M02", 2, dialogues["DanLang3"]);
            Npc(world, "OngLao", HumanPrefab, L.OldMan, "Ông lão", "Nói chuyện với ông lão", "talk:ong-lao", "M02", 3, dialogues["OngLao"]);

            // M03 · T5: Bà Vú's letter board (an academy board with B, C: new / review, reward only the first time).
            Spot<AcademySpot>(world, "BangChu", () => Prop(world, "BangChu", LoadSprite(WoodPile), L.AlphabetBoard, 0.9f), s =>
            {
                s.Setup("Bảng chữ của Bà Vú", "Xem bảng chữ", "academy:bang-chu", 1.6f, "M03");
                s.SetupAcademy(new[] { "B", "C" }, "BẢNG CHỮ CỦA BÀ VÚ", "Bà Vú");
            });
            // M03 · T6: OPEN, then THANK-YOU for +5 coin.
            Spot<ChestSpot>(world, "RuongTapSu", () => Prop(world, "RuongTapSu", chest, L.TrainingChest, 0.6f), s =>
            {
                s.Setup("Rương Tập Sự", "Mở Rương Tập Sự", "open:ruong-tap-su", 1.5f, "M03", 1);
                s.SetupLock(ChestLock.Fixed, "OPEN", null, "THANK-YOU", chest, "bờ hồ · Làng Khởi Đầu");
                s.SetupReward(20, 10);
                ChestArtSetup.Apply(s);
            });
            // M03 · T7: a chest that teaches a new letter on the spot (L).
            Spot<ChestSpot>(world, "RuongChu", () => Prop(world, "RuongChu", chest, L.LetterChest, 0.6f), s =>
            {
                s.Setup("Rương Chữ", "Mở Rương Chữ", "open:ruong-chu", 1.5f, "M03", 2);
                s.SetupLock(ChestLock.Fixed, "L", null, "THANK-YOU", chest, "nắp khắc chữ lạ · Làng Khởi Đầu");
                s.SetupReward(30, 15);
                ChestArtSetup.Apply(s);
            });
            // M04 · T8.
            Spot<StationSpot>(world, "TramLuyenTap", () => Empty(world, "TramLuyenTap", L.Station),
                s => s.Setup("Trạm Luyện Tập", "Vào Trạm Luyện Tập", "station:done", 1.8f));
            // M05 · T9: the chief sends Pim after the goblin and teaches STUCK (PLEASE stands in while STUCK is off).
            Npc(world, "TruongLang", HumanPrefab, L.Chief, "Trưởng làng", "Nói chuyện với Trưởng làng", "talk:truong-lang", "M05", 0,
                dialogues["TruongLang_M05"]);
            Spot<MonsterSpot>(world, "GoblinLac", () => GoblinBody(world, "GoblinLac", L.StrayGoblin), s =>
            {
                s.Setup("Goblin lạc", "Đánh Goblin lạc", "defeat:goblin-lac", 2f, "M05", 1);
                s.SetupFight(new[] { "B" }, new string[0], "trộm bánh · Làng Khởi Đầu");
                // One blow (any passing score) and no hits back: it only teaches "stance → sign".
                s.SetupStats(7, 12f, 0, 1, 20, 5);
                s.RespawnDaily = false;
            });
            // M05 · T10: the rune door of the dungeon's antechamber, I then OPEN.
            var rock = LoadSprite(Rocks + "Rock3.png");
            Spot<DoorSpot>(world, "CuaRuneTienSanh", () => Prop(world, "CuaRuneTienSanh", rock, L.AntechamberDoor, 1.2f), s =>
            {
                s.Setup("Cửa rune tiền sảnh", "Mở cửa rune", "open:cua-rune-tien-sanh", 1.6f, "M05", 2);
                s.SetupDoor(DoorMode.Sequence, new[] { "I", "OPEN" }, null, rock, "cửa khắc chữ I · Tiền sảnh Hầm Rễ Cây");
            });
            // M05 · T11: the village shrine, the only place that saves.
            Spot<ShrineSpot>(world, "DenGhiNho", () =>
            {
                var go = Prop(world, "DenGhiNho", LoadSprite(GoldStones + "Gold Stone 6.png"), L.Shrine, 1f);
                var respawn = new GameObject("Respawn").transform;
                respawn.SetParent(go.transform, false);
                respawn.position = L.ShrineRespawn;
                return go;
            }, s =>
            {
                s.Setup("Đền Ghi Nhớ", "Kích hoạt Đền Ghi Nhớ", "save:den-ghi-nho", 1.6f, "M05", 3);
                s.SetupShrine("C", s.transform.Find("Respawn"), L.ShrineRespawnLevel, "Làng Khởi Đầu");
            });
            // Daily loop: review chests refill from the first login after Chapter 0.
            for (int i = 0; i < L.ReviewChests.Length; i++)
            {
                string name = "RuongOn" + (i + 1);
                int rank = i;
                var at = L.ReviewChests[i];
                Spot<ChestSpot>(world, name, () => Prop(world, name, chest, at, 0.55f), s =>
                {
                    s.Setup("Rương Ôn", "Mở Rương Ôn", "open:ruong-on-" + (rank + 1), 1.2f, "M06");
                    s.SetupLock(ChestLock.Review, null, null, "THANK-YOU", chest, "hồi lại mỗi ngày · Làng Khởi Đầu", rank);
                    s.SetupReward(40, 20);
                    ChestArtSetup.Apply(s);
                });
            }
            // The dungeon proper opens at M10; Chapter 0 only goes as far as the antechamber door.
            Spot<DungeonGateSpot>(world, "CuaHam", () => Prop(world, "CuaHam", LoadSprite(Rocks + "Rock4.png"), L.DungeonDoor, 1f), s =>
            {
                s.Setup("Cửa hầm D1", "Vào Hầm D1", "enter:d1", 1.6f, "M10");
                s.SetupGate(true, "D1 · Hầm Rễ Cây", "M10 · Thử thách thứ nhất", 4, "100 coin · 300 EXP", "Ấn Đất",
                    "F, OPEN, A/T", Point(world, "D1_Arrival", L.DungeonArrival), L.DungeonArrivalLevel);
            });
        }

        // ---- Lâu Đài Bình Minh: M06–M07 ----

        private static void BuildCastle(Transform world, Dictionary<string, DialogueAsset> dialogues)
        {
            // Blocks the way up until the king's summons (end of Chapter 0).
            Spot<GateSpot>(world, "LinhGac", () => Character(HumanPrefab, world, "LinhGac", L.Guard), s =>
            {
                s.Setup("Lính gác", "Nói chuyện với lính gác", "open:cong-lau-dai", 1.8f);
                s.SetupGate(new[] { "OPEN" }, null, "M06", 0, "Lính gác: “Chưa có lệnh vua, chưa được lên.”", "cổng Lâu Đài Bình Minh");
            });
            Npc(world, "QuanChuLe", Villager1Prefab, L.Herald, "Quan chủ lễ", "Dự Lễ Chọn Kế Vị", "talk:le-chon-ke-vi", "M06", 1,
                dialogues["LeChonKeVi"]);
            Npc(world, "PhapSuLam", Villager2Prefab, L.Mage, "Pháp sư Lam", "Nói chuyện với Pháp sư Lam", "talk:phap-su-lam", "M07", 0,
                dialogues["PhapSuLam"]);
            Spot<AcademySpot>(world, "HocVien", () => Empty(world, "HocVien", L.Academy), s =>
            {
                s.Setup("Học Viện", "Vào Học Viện", "academy:hoc-vien", 1.6f, "M07", 1);
                s.SetupAcademy(new[] { "O", "F", "H", "P" }, "HỌC VIỆN · LÂU ĐÀI BÌNH MINH", "Pháp sư Lam");
            });
        }

        // ---- Bìa Làng: M09 ----

        private static void BuildOutskirts(Transform world, Dictionary<string, DialogueAsset> dialogues)
        {
            Npc(world, "BaVuBiVay", NannyPrefab, L.NannyBesieged, "Bà Vú", "Giúp Bà Vú", "talk:ba-vu-bi-vay", "M09", 0,
                dialogues["BaVu_BiVay"]);
            Goblin(world, "Goblin1", L.Goblin1, "Goblin", "defeat:goblin-1", "M09", 1, new[] { "B" }, new string[0], false, "bìa làng");
            Goblin(world, "Goblin2", L.Goblin2, "Goblin", "defeat:goblin-2", "M09", 2, new[] { "O" }, new string[0], false, "bìa làng");
            Goblin(world, "GoblinLangThang", L.WanderingGoblin, "Goblin lang thang", "defeat:goblin-lang-thang", "M09", 0,
                new string[0], new string[0], true, "bìa làng");
        }

        private static void Goblin(Transform world, string name, Vector3 at, string display, string eventId, string fromQuest,
            int fromStep, string[] fixedSigns, string[] pool, bool daily, string sub)
        {
            Spot<MonsterSpot>(world, name, () => GoblinBody(world, name, at), s =>
            {
                s.Setup(display, "Đánh " + display, eventId, 2f, fromQuest, fromStep);
                s.SetupFight(fixedSigns, pool, sub);
                s.SetupStats(20, 12f, 10, 2, 20, 5);
                s.RespawnDaily = daily;
            });
        }

        // ---- Đảo Nhỏ ----

        private static void BuildIsland(Transform world, Sprite chest)
        {
            Spot<ChestSpot>(world, "RuongAn", () => Prop(world, "RuongAn", chest, L.HiddenChest, 0.6f), s =>
            {
                s.Setup("Rương ẩn", "Mở rương ẩn", "open:ruong-an", 1.5f, "M04");
                s.SetupLock(ChestLock.Letter, null, null, "THANK-YOU", chest, "Đảo Nhỏ");
                s.SetupReward(60, 15);
                ChestArtSetup.Apply(s);
            });
        }

        // ---- Hầm D1: M10 ----

        private static void BuildDungeon(Transform world, Dictionary<string, DialogueAsset> dialogues, Sprite chest)
        {
            Spot<DungeonGateSpot>(world, "CongVeLang", () => Prop(world, "CongVeLang", LoadSprite(GoldStones + "Gold Stone 2.png"), L.WayBack, 1f), s =>
            {
                s.Setup("Làng Khởi Đầu", "Về làng", "exit:d1", 1.4f, "M10", 1);
                s.SetupGate(false, null, null, 0, null, null, null, Point(world, "VeLang_Arrival", L.BackFromDungeon), L.BackFromDungeonLevel);
            });
            var rune = LoadSprite(Rocks + "Rock3.png");
            Spot<DoorSpot>(world, "CuaRune", () => Prop(world, "CuaRune", rune, L.RuneDoor, 1.2f), s =>
            {
                s.Setup("Cửa rune", "Mở cửa rune", "open:cua-rune", 1.6f, "M10", 1);
                s.SetupDoor(DoorMode.Sequence, new[] { "F", "OPEN" }, null, rune, "cửa khắc chữ F · Hầm D1");
            });
            var pair = LoadSprite(Rocks + "Rock2.png");
            Spot<DoorSpot>(world, "PhongCapAT", () => Prop(world, "PhongCapAT", pair, L.PairRoom, 1.2f), s =>
            {
                s.Setup("Phòng cặp dễ nhầm", "Chọn cửa", "open:phong-cap-at", 1.6f, "M10", 2);
                s.SetupDoor(DoorMode.Choices, null, dialogues["PhongCap_AT"], pair, "Hầm D1");
            });
            Spot<ChestSpot>(world, "AnDat", () => Prop(world, "AnDat", chest, L.EarthSeal, 0.7f), s =>
            {
                s.Setup("Ấn Đất", "Nhận Ấn Đất", "seal:an-dat", 1.5f, "M10", 3);
                s.SetupLock(ChestLock.Fixed, "OPEN", null, "THANK-YOU", chest, "phần thưởng Hầm D1");
                s.SetupReward(300, 100);
                ChestArtSetup.Apply(s);
            });
            Spot<MonsterSpot>(world, "BoRe", () =>
            {
                var bug = Character(GoblinPrefab, world, "BoRe", L.RootBug);
                bug.transform.localScale = Vector3.one * 0.65f;
                return bug;
            }, s =>
            {
                s.Setup("Bọ rễ", "Đánh Bọ rễ", "defeat:bo-re", 2f, "M10", 1);
                s.SetupFight(new string[0], new[] { "E", "N" }, "Hầm D1");
                s.RespawnDaily = true;
            });
        }

        // ---- helpers ----

        /// <summary>
        /// The interactable <paramref name="name"/>: made by <paramref name="create"/> when missing (and then set up), or
        /// the existing one, set up again only on a layout upgrade. Its position is never touched once it exists.
        /// </summary>
        private static T Spot<T>(Transform world, string name, Func<GameObject> create, Action<T> configure) where T : Interactable
        {
            var existing = world.Find(name);
            bool fresh = existing == null;
            var go = fresh ? create() : existing.gameObject;
            if (go.transform.parent != world) go.transform.SetParent(world, true);
            var spot = go.GetComponent<T>();
            if (spot == null)
            {
                spot = go.AddComponent<T>();
                fresh = true;
            }
            if (fresh || _configureAll)
            {
                configure(spot);
                EditorUtility.SetDirty(spot);
            }
            return spot;
        }

        private static void Npc(Transform world, string name, string prefab, Vector3 at, string display, string prompt, string eventId,
            string fromQuest, int fromStep, DialogueAsset dialogue)
        {
            Spot<NpcSpot>(world, name, () => Character(prefab, world, name, at), s =>
            {
                s.Setup(display, prompt, eventId, 1.6f, fromQuest, fromStep);
                s.Dialogue = dialogue;
            });
        }

        private static GameObject GoblinBody(Transform world, string name, Vector3 at)
        {
            var goblin = Character(GoblinPrefab, world, name, at);
            goblin.transform.localScale = Vector3.one * 0.75f; // as the NPC prefabs
            return goblin;
        }

        private static GameObject Empty(Transform world, string name, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            go.transform.position = at;
            return go;
        }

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
            Label(canvasTransform, "DungeonSign", "HẦM D1 · CẦN LỆNH PHÁP SƯ", L.DungeonDoorSign);
            Label(canvasTransform, "BoardSign", "BẢNG CHỮ", L.AlphabetBoardSign);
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
