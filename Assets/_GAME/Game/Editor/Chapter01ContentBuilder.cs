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

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// Tools/SignQuest/Build Chapter 0–1 Content: the quest and dialogue assets of the chapter and the content scene
    /// with its interactables, placed on Map.unity. Assets and scene objects that already exist are left alone (only
    /// missing ones are added), so positions and text tuned by hand survive a rebuild.
    /// </summary>
    public static class Chapter01ContentBuilder
    {
        public const string ScenePath = "Assets/_GAME/Scenes/Chapter01_Content.unity";
        private const string Content = "Assets/_GAME/Game/Content";
        private const string NannyPrefab = "Assets/_GAME/Prefabs/NPC/Gwen.prefab";
        private const string Villager1Prefab = "Assets/_GAME/Prefabs/NPC/Maokai.prefab";
        private const string Villager2Prefab = "Assets/_GAME/Prefabs/NPC/Ryze.prefab";
        private const string GoblinPrefab = "Assets/HeroEditor4D/FantasyHeroes/Prefabs/Goblin.prefab";

        // World positions on Map.unity around Pim's start (20, -8), on the same ground level (the demo's spots).
        private static readonly Vector3 NannyAt = new Vector3(22.8f, -7.4f, 0f);
        private static readonly Vector3 Villager1At = new Vector3(21.0f, -10.2f, 0f);
        private static readonly Vector3 Villager2At = new Vector3(23.6f, -9.2f, 0f);
        private static readonly Vector3 ChestAt = new Vector3(17.6f, -9.9f, 0f);
        private static readonly Vector3 GoblinAt = new Vector3(13.0f, -3.8f, 0f);
        // The map's red barracks north of Bà Vú: the spot at its door, the ribbon on its roof.
        private static readonly Vector3 StationAt = new Vector3(23.5f, 2.6f, 0f);
        private static readonly Vector3 StationSignAt = new Vector3(23.5f, 4.95f, 0f);

        [MenuItem("Tools/SignQuest/Build Chapter 0–1 Content")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var dialogues = Dialogues();
            Quests();

            bool exists = File.Exists(ScenePath);
            var scene = exists
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Assets loaded after NewScene/OpenScene (they unload unused assets).
            dialogues = Dialogues();
            var chest = TinyArt.ChestClosed.Sprite;

            var world = Root(scene, "Chapter01");
            if (Missing(world, "BaVu"))
            {
                var nanny = Character(NannyPrefab, world, "BaVu", NannyAt);
                var spot = nanny.AddComponent<NpcSpot>();
                spot.Setup("Bà Vú", "Nói chuyện với Bà Vú", "talk:ba-vu");
                spot.Dialogue = dialogues["BaVu_M01"];
            }
            if (Missing(world, "DanLang1"))
            {
                var go = Character(Villager1Prefab, world, "DanLang1", Villager1At);
                var spot = go.AddComponent<NpcSpot>();
                spot.Setup("Dân làng", "Chào dân làng", "talk:dan-lang-1", 1.6f, "M02");
                spot.Dialogue = dialogues["DanLang1"];
            }
            if (Missing(world, "DanLang2"))
            {
                var go = Character(Villager2Prefab, world, "DanLang2", Villager2At);
                var spot = go.AddComponent<NpcSpot>();
                spot.Setup("Người bán hàng", "Nói chuyện", "talk:dan-lang-2", 1.6f, "M02", 1);
                spot.Dialogue = dialogues["DanLang2"];
            }
            if (Missing(world, "RuongTapSu"))
            {
                var go = new GameObject("RuongTapSu", typeof(SpriteRenderer));
                go.transform.SetParent(world, false);
                go.transform.position = ChestAt;
                go.transform.localScale = Vector3.one * 0.6f;
                go.GetComponent<SpriteRenderer>().sprite = chest;
                var spot = go.AddComponent<ChestSpot>();
                spot.Setup("Rương Tập Sự", "Mở Rương Tập Sự", "open:ruong-tap-su", 1.5f, "M03");
                spot.SetupLock(ChestLock.Fixed, "OPEN", null, "THANK-YOU", chest, "bờ hồ · Làng Khởi Đầu");
            }
            if (Missing(world, "Goblin1"))
            {
                var goblin = Character(GoblinPrefab, world, "Goblin1", GoblinAt);
                goblin.transform.localScale = Vector3.one * 0.75f; // as the NPC prefabs
                var spot = goblin.AddComponent<MonsterSpot>();
                spot.Setup("Goblin", "Đánh Goblin", "defeat:goblin-1", 2f);
                spot.SetupFight(new[] { "B" }, new[] { "O", "C" }, "bìa làng");
            }
            if (Missing(world, "TramLuyenTap"))
            {
                var go = new GameObject("TramLuyenTap");
                go.transform.SetParent(world, false);
                go.transform.position = StationAt;
                go.AddComponent<StationSpot>().Setup("Trạm Luyện Tập", "Vào Trạm Luyện Tập", "station:done", 1.8f);
            }
            if (Missing(world, "Labels")) BuildLabels(world);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Game] Content scene {(exists ? "updated" : "written")}: {ScenePath} · Bà Vú {NannyAt}, dân làng {Villager1At} / {Villager2At}, " +
                      $"rương {ChestAt}, goblin {GoblinAt}, trạm {StationAt}");
        }

        // ---- assets ----

        /// <summary>The chapter's quests in story order, created when missing.</summary>
        public static QuestDefinition[] Quests()
        {
            var m03 = Quest("M03", "Rương Tập Sự", null,
                Step("Mở Rương Tập Sự bên hồ (OPEN)", "open:ruong-tap-su"),
                Step("Luyện ở Trạm Luyện Tập (nhà lính)", "station:done"),
                Step("Mở Sổ Ký Hiệu (phím B)", "book:open"));
            var m02 = Quest("M02", "Không ai hiểu", m03,
                Step("Chào dân làng (HELLO)", "talk:dan-lang-1"),
                Step("Trả lời người bán hàng (NO)", "talk:dan-lang-2", 10));
            var m01 = Quest("M01", "Buổi sáng ở làng", m02, Step("Chào Bà Vú (HELLO, YES)", "talk:ba-vu", 10));
            AssetDatabase.SaveAssets();
            return new[] { m01, m02, m03 };
        }

        private static QuestStepDef Step(string text, string on, int exp = 0) =>
            new QuestStepDef { Text = text, CompleteOn = on, RewardExp = exp };

        private static QuestDefinition Quest(string id, string title, QuestDefinition next, params QuestStepDef[] steps)
        {
            string path = $"{Content}/Quests/{id}.asset";
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (quest != null) return quest;
            EnsureFolder($"{Content}/Quests");
            quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.Id = id;
            quest.Type = QuestType.Main;
            quest.Chapter = "CHƯƠNG 0";
            quest.Title = title;
            quest.Next = next;
            quest.Steps = steps.ToList();
            AssetDatabase.CreateAsset(quest, path);
            return quest;
        }

        private static Dictionary<string, DialogueAsset> Dialogues()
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
                    Card("YES", "“Có ạ, cháu đói”", fallback: null, toast: "Bà Vú: “Vậy ăn sáng thôi! Ăn xong ra làng chào mọi người nhé.”"),
                    Card("NO", "“Cháu không đói”", toast: "Bà Vú: “Không đói à? Vậy ra làng chào mọi người nhé.”")));
            nanny.IntroChapter = "CHƯƠNG 0";
            nanny.IntroDescription = "Người nuôi Pim từ nhỏ, hiểu Pim hơn ai hết.";
            nanny.IntroLocation = "Nhà Bà Vú · Làng Khởi Đầu";
            EditorUtility.SetDirty(nanny);
            var villager1 = Dialogue("DanLang1", "Dân làng", "M02 · Không ai hiểu", null,
                Line("“Ơ, cậu bé này làng mình à? Làm gì mà vẫy tay thế?”", null,
                    Card("HELLO", "“Chào bác”", toast: "Dân làng lắc đầu, không hiểu Pim.")));
            var villager2 = Dialogue("DanLang2", "Người bán hàng", "M02 · Không ai hiểu", null,
                Line("“Cậu muốn mua gì à?”",
                    "Người bán hàng hỏi “Cậu muốn mua gì à?”. Học NO để trả lời.",
                    Card("NO", "“Không ạ”", toast: "Người bán hàng nhún vai. Không ai ở đây hiểu ký hiệu…")));
            AssetDatabase.SaveAssets();
            return new Dictionary<string, DialogueAsset>
            {
                ["BaVu_M01"] = nanny, ["BaVu_Again"] = again, ["DanLang1"] = villager1, ["DanLang2"] = villager2,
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

        // ---- scene ----

        private static Transform Root(Scene scene, string name)
        {
            var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
            return existing != null ? existing.transform : new GameObject(name).transform;
        }

        private static bool Missing(Transform root, string child) => root.Find(child) == null;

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

        /// <summary>World labels on an overlay canvas below the HUD: "TRẠM LUYỆN TẬP" over the barracks.</summary>
        private static void BuildLabels(Transform world)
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

            var ribbon = SmallRibbon(canvasGo.transform, "StationSign", 0.45f, 6f, TinyArt.SmallRibbonYellow);
            var rt = Rect(ribbon);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            Outlined(NoWrap(Text(ribbon.transform, "Text", "TRẠM LUYỆN TẬP", 12f, ThemeFont.Body, 800, ThemeToken.White,
                TextAlignmentOptions.Center)));
            var label = ribbon.AddComponent<WorldLabel>();
            var so = new SerializedObject(label);
            so.FindProperty("worldPosition").vector3Value = StationSignAt;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
