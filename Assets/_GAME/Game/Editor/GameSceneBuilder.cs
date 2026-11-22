using System;
using SignQuest.UI;
using SignQuest.UI.Editor;
using SignQuest.UI.TestScenes;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static SignQuest.UI.Editor.UIBuilder;

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// Game.unity: the UI, the SignInput prefab and the <see cref="Game"/> entry point, wired to the sign catalog,
    /// the video library and the chapter's quests. No interactables: those live in the chapter's content scene, and
    /// the map in Map.unity; <see cref="Game"/> loads both additively on Play. Rebuilding overwrites the scene.
    /// </summary>
    public static class GameSceneBuilder
    {
        /// <summary>
        /// Raised after the scene is assembled and before it is saved, so other editor code (the demo layer) can add its
        /// objects without the game depending on it.
        /// </summary>
        public static event Action<GameSceneParts> SceneBuilt;

        public const string ScenePath = "Assets/_GAME/Scenes/Game.unity";
        public const string QuestsFolder = "Assets/_GAME/Game/Content/Quests";

        private const string Cursors = "Assets/Tiny Swords/UI Elements/Cursors/";
        private static readonly TinyArt Hand = new TinyArt(Cursors + "Cursor_02.png");
        private static readonly TinyArt Arrow = new TinyArt("Assets/HeroEditor4D/Common/Images/Icons/Arrow.png");
        /// <summary>Corner brackets, sheet order: top-left, top-right, bottom-left, bottom-right.</summary>
        private static readonly TinyArt[] Corners =
        {
            new TinyArt(Cursors + "Cursor_04.png", subSprite: "Cursor_04_0"),
            new TinyArt(Cursors + "Cursor_04.png", subSprite: "Cursor_04_1"),
            new TinyArt(Cursors + "Cursor_04.png", subSprite: "Cursor_04_2"),
            new TinyArt(Cursors + "Cursor_04.png", subSprite: "Cursor_04_3"),
        };

        [MenuItem("Tools/SignQuest/Build Game Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var paths = new[]
            {
                FoundationBuilder.UIRootPath, HudExploreBuilder.HudPath, HudExploreBuilder.ToastPath,
                HudExploreBuilder.KeyPromptPath, LearnSignBuilder.PopupPath, PracticeBuilder.PopupPath,
                EncounterBuilder.PopupPath, DialogueBuilder.PopupPath, SignBookBuilder.PopupPath,
                SignInputBuilder.PrefabPath, ShrineBuilder.PopupPath, DungeonWarningBuilder.PopupPath,
                AcademyBuilder.PopupPath, NewAreaBuilder.BannerPath,
            };
            var p = new GameObject[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                p[i] = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                if (p[i] != null) continue;
                Debug.LogError($"[Game] {paths[i]} missing (UI prefabs: run their Tools/SignQuest/UI builders first)");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // After NewScene: it unloads unused assets, which would invalidate assets loaded before.
            var library = SignVideoLibraryBuilder.Build();
            var catalog = AssetDatabase.LoadAssetAtPath<SignCatalogAsset>(SignCatalogAsset.AssetPath);
            if (catalog == null) Debug.LogError("[Game] No sign catalog: run Tools/SignQuest/Sync Sign Catalog first");

            UIBuilder.Instantiate(p[9], null); // SignInput: recognizer + CameraFeedService + SignInputService
            var uiRoot = UIBuilder.Instantiate(p[0], null);
            var hudCanvas = uiRoot.transform.Find("HUDCanvas");
            var popups = uiRoot.transform.Find("PopupCanvas");
            var toastCanvas = uiRoot.transform.Find("ToastCanvas");
            var hud = UIBuilder.Instantiate(p[1], hudCanvas);
            var banner = UIBuilder.Instantiate(p[13], hudCanvas);
            banner.SetActive(false);
            var guide = BuildGuide(hudCanvas);
            var keyPrompt = UIBuilder.Instantiate(p[3], hudCanvas);
            keyPrompt.SetActive(false);
            UIBuilder.Instantiate(p[2], toastCanvas);
            var book = UIBuilder.Instantiate(p[8], popups);
            var practice = UIBuilder.Instantiate(p[5], popups);
            var encounter = UIBuilder.Instantiate(p[6], popups);
            var dialogue = UIBuilder.Instantiate(p[7], popups);
            var academy = UIBuilder.Instantiate(p[12], popups);
            var shrine = UIBuilder.Instantiate(p[10], popups);
            var dungeon = UIBuilder.Instantiate(p[11], popups);
            // The lesson opens over the dialogue and the fight, so it must draw on top.
            var learn = UIBuilder.Instantiate(p[4], popups);
            var coach = BuildCoach(popups);

            var root = new GameObject("Game");
            var interaction = root.AddComponent<InteractionController>();
            Assign(interaction, "keyPrompt", keyPrompt.GetComponent<KeyPrompt>());
            var game = root.AddComponent<Game>();
            Assign(game, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(game, "learn", learn.GetComponent<LearnSignScreen>());
            Assign(game, "practice", practice.GetComponent<PracticeScreen>());
            Assign(game, "encounter", encounter.GetComponent<EncounterScreen>());
            Assign(game, "dialogue", dialogue.GetComponent<DialogueScreen>());
            Assign(game, "book", book.GetComponent<SignBookScreen>());
            Assign(game, "shrine", shrine.GetComponent<ShrineScreen>());
            Assign(game, "dungeon", dungeon.GetComponent<DungeonWarningScreen>());
            Assign(game, "academy", academy.GetComponent<AcademyScreen>());
            Assign(game, "banner", banner.GetComponent<NewAreaBanner>());
            Assign(game, "regions", root.AddComponent<RegionTracker>());
            Assign(game, "guide", guide);
            Assign(game, "coach", coach);
            Assign(game, "interaction", interaction);
            var help = BuildHelp(hudCanvas);
            Assign(game, "help", help);
            var debugPanel = BuildDebugPanel(toastCanvas);
            debugPanel.SetActive(false);
            Assign(game, "catalog", catalog);
            Assign(game, "videos", library);
            var so = new SerializedObject(game);
            var list = so.FindProperty("quests");
            var quests = Chapter01Assets.Quests();
            list.arraySize = quests.Length;
            for (int i = 0; i < quests.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = quests[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            SceneBuilt?.Invoke(new GameSceneParts
            {
                Root = root, Game = game, HudCanvas = hudCanvas, ToastCanvas = toastCanvas, Help = help, DebugPanel = debugPanel,
            });
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Game] Scene written to " + ScenePath + ". Play it: Map.unity and the content scene load on top.");
        }

        private static GameObject BuildHelp(Transform hudCanvas)
        {
            var panel = New("DemoHelp", hudCanvas);
            Center(Rect(panel), 600f, 220f);
            Rounded(panel, ThemeToken.NightPanel, 10f).raycastTarget = false;
            var text = Text(panel.transform, "Text",
                "<b>SIGNQUEST · DEMO</b>  (F1 ẩn/hiện)\n" +
                "WASD / mũi tên · đi     E · nói chuyện, mở rương, đánh quái, vào trạm\n" +
                "B · Sổ Ký Hiệu     C · camera HUD (nhận diện tự do)     R · thử lại máy nhận diện\n" +
                "Đi theo mũi tên vàng tới việc tiếp theo · Đền Ghi Nhớ (giữa làng) là chỗ duy nhất lưu game\n" +
                "Esc · đóng popup     1 / 2 / 3 · chọn câu trả lời bằng phím",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, 16f, 12f, 16f, 12f);
            panel.SetActive(false);
            return panel;
        }

        /// <summary>Arrow around Pim + its label, and the hand over the objective; behind the HUD panels.</summary>
        private static QuestGuide BuildGuide(Transform hudCanvas)
        {
            var root = New("QuestGuide", hudCanvas);
            root.transform.SetSiblingIndex(1);
            Stretch(Rect(root));

            var arrow = Picture(root.transform, "Arrow", Arrow, Px(44f, 44f), new Vector2(0.5f, 0.5f));
            Themed(arrow, ThemeToken.Gold);
            var outline = arrow.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.09f, 0.06f, 1f);
            outline.effectDistance = new Vector2(3f, -3f);

            var label = Outlined(NoWrap(Text(root.transform, "Label", "Bà Vú · 6 m", 11f, ThemeFont.Body, 700,
                ThemeToken.White, TextAlignmentOptions.Center)));
            Point(label.rectTransform, Px(200f, 20f), new Vector2(0.5f, 0.5f));
            var hand = Picture(root.transform, "Hand", Hand, Px(70f, 70f), HandTip);

            var guide = root.AddComponent<QuestGuide>();
            Assign(guide, "arrow", arrow.rectTransform);
            Assign(guide, "label", label);
            Assign(guide, "hand", hand.rectTransform);
            return guide;
        }

        // The tip of the index finger in Cursor_02 (64 px, the hand is drawn in the middle).
        private static readonly Vector2 HandTip = new Vector2(0.38f, 0.73f);

        /// <summary>Coach marks: 4 dim pieces around the hole, corner brackets, the tapping hand, the paper note.</summary>
        private static CoachMarks BuildCoach(Transform popups)
        {
            var root = New("Coach", popups);
            Stretch(Rect(root));
            var dims = new RectTransform[4];
            string[] dimNames = { "DimTop", "DimBottom", "DimLeft", "DimRight" };
            for (int i = 0; i < dims.Length; i++)
            {
                var dim = New(dimNames[i], root.transform, typeof(Image));
                dim.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.07f, 0.86f);
                dims[i] = Point(Rect(dim), Vector2.zero, Vector2.zero);
            }
            var corners = new RectTransform[4];
            var cornerPivots = new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(1f, 0f) };
            for (int i = 0; i < corners.Length; i++)
                corners[i] = Picture(root.transform, "Corner" + i, Corners[i], Px(30f, 30f), cornerPivots[i]).rectTransform;
            var hand = Picture(root.transform, "Hand", Hand, Px(80f, 80f), HandTip);

            var panel = New("Panel", root.transform);
            Point(Rect(panel), Px(300f, 110f), new Vector2(0.5f, 0.5f));
            ArtFrame(panel, TinyArt.Paper, 0.375f).raycastTarget = true;
            Box<VerticalLayoutGroup>(panel, ArtPadding(TinyArt.Paper, 0.375f, 8f, 2f), 5f, TextAnchor.UpperLeft, true);
            Fit(panel, false, true);
            var title = Text(panel.transform, "Title", "Video mẫu", 14f, ThemeFont.Body, 800, ThemeToken.Ink);
            var text = Text(panel.transform, "Text", "Xem người mẫu ký trước.", 12f, ThemeFont.Body, 400, ThemeToken.Ink);
            var footer = New("Footer", panel.transform);
            Box<HorizontalLayoutGroup>(footer, 0f, 0f, 4f, 0f, 10f, TextAnchor.MiddleLeft);
            var step = NoWrap(Text(footer.transform, "Step", "1 / 4", 11f, ThemeFont.Body, 700, ThemeToken.InkMuted));
            var skip = NoWrap(Text(footer.transform, "Skip", "Esc · bỏ qua", 10f, ThemeFont.Body, 400, ThemeToken.InkMuted,
                TextAlignmentOptions.Right));
            Size(skip.gameObject, -1f, -1f, 1f);
            var next = ArtButton(footer.transform, "Next", "Tiếp", TinyArt.BigButtonBlue, 0.25f, 34f, 12f, 700);
            Size(next.gameObject, 90f, 34f);

            var coach = root.AddComponent<CoachMarks>();
            Assign(coach, "dimTop", dims[0]);
            Assign(coach, "dimBottom", dims[1]);
            Assign(coach, "dimLeft", dims[2]);
            Assign(coach, "dimRight", dims[3]);
            var so = new SerializedObject(coach);
            var list = so.FindProperty("corners");
            list.arraySize = corners.Length;
            for (int i = 0; i < corners.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = corners[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Assign(coach, "hand", hand.rectTransform);
            Assign(coach, "panel", Rect(panel));
            Assign(coach, "title", title);
            Assign(coach, "text", text);
            Assign(coach, "step", step);
            Assign(coach, "next", next);
            Assign(coach, "nextLabel", next.GetComponentInChildren<TextMeshProUGUI>());
            root.SetActive(false);
            return coach;
        }

        private static Image Picture(Transform parent, string name, TinyArt art, Vector2 size, Vector2 pivot)
        {
            var image = New(name, parent, typeof(Image)).GetComponent<Image>();
            image.sprite = art.Sprite;
            if (image.sprite == null) Debug.LogWarning("[Game] Sprite missing: " + art.Path + " " + art.SubSprite);
            image.raycastTarget = false;
            Point(image.rectTransform, size, pivot);
            return image;
        }

        /// <summary>Anchored at the parent's center, so runtime code positions it in the parent's local space.</summary>
        private static RectTransform Point(RectTransform rt, Vector2 size, Vector2 pivot)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        // On the toast canvas so it stays above full-screen popups.
        private static GameObject BuildDebugPanel(Transform canvas)
        {
            var panel = New("DebugPanel", canvas);
            var rt = Rect(panel);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = Px(12f, 100f);
            rt.sizeDelta = Px(270f, 190f);
            Rounded(panel, ThemeToken.NightPanel, 8f, 0.85f).raycastTarget = false;
            var text = Text(panel.transform, "Text", "SIGN INPUT", 10f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.richText = true;
            Stretch(text.rectTransform, 8f, 6f, 8f, 6f);
            var debug = panel.AddComponent<SignInputDebugPanel>();
            Assign(debug, "text", text);
            return panel;
        }
    }
}

namespace SignQuest.Game.Editor
{
    /// <summary>The parts of a freshly built Game.unity, for <see cref="GameSceneBuilder.SceneBuilt"/>.</summary>
    public sealed class GameSceneParts
    {
        public GameObject Root;
        public Game Game;
        public Transform HudCanvas;
        public Transform ToastCanvas;
        /// <summary>The F1 key panel (centred on the HUD canvas, hidden).</summary>
        public GameObject Help;
        /// <summary>The sign input debug panel (toast canvas, bottom left, hidden): nothing toggles it until a tool does.</summary>
        public GameObject DebugPanel;
    }
}
