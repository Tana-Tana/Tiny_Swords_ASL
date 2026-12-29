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
            var cameraCheck = BuildCameraCheck(popups, AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.CameraFeedViewPath));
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
            Assign(game, "cameraCheck", cameraCheck);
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
            Center(Rect(panel), 600f, 240f);
            Rounded(panel, ThemeToken.NightPanel, 10f).raycastTarget = false;
            var text = Text(panel.transform, "Text",
                "<b>SIGNQUEST</b>  (F1 ẩn/hiện)\n" +
                "WASD / mũi tên · đi     E · nói chuyện, mở rương, đánh quái, vào trạm\n" +
                "Tab · gợi ý mức tiếp theo     V · video mẫu chậm (khi có gợi ý mức 2)\n" +
                "B · Sổ Ký Hiệu     J · nhiệm vụ     M · bản đồ     C · camera HUD     R · thử lại máy nhận diện\n" +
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
            Point(Rect(panel), Px(400f, 130f), new Vector2(0.5f, 0.5f)); // wide enough for 3–4 lines at body size
            ArtFrame(panel, TinyArt.Paper, 0.375f).raycastTarget = true;
            Box<VerticalLayoutGroup>(panel, ArtPadding(TinyArt.Paper, 0.375f, 8f, 2f), 5f, TextAnchor.UpperLeft, true);
            Fit(panel, false, true);
            var title = Text(panel.transform, "Title", "Video mẫu", 18f, ThemeFont.Body, 800, ThemeToken.Ink);
            var text = Text(panel.transform, "Text", "Xem người mẫu ký trước.", 15f, ThemeFont.Body, 400, ThemeToken.Ink);
            var footer = New("Footer", panel.transform);
            Box<HorizontalLayoutGroup>(footer, 0f, 0f, 4f, 0f, 10f, TextAnchor.MiddleLeft);
            var step = NoWrap(Text(footer.transform, "Step", "1 / 4", 14f, ThemeFont.Body, 700, ThemeToken.InkMuted));
            var skip = NoWrap(Text(footer.transform, "Skip", "Esc · bỏ qua", 13f, ThemeFont.Body, 400, ThemeToken.InkMuted,
                TextAlignmentOptions.Right));
            Size(skip.gameObject, -1f, -1f, 1f);
            var next = ArtButton(footer.transform, "Next", "Tiếp", TinyArt.BigButtonBlue, 0.25f, 38f, 15f, 700);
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
            Assign(coach, "skipLabel", skip);
            root.SetActive(false);
            return coach;
        }

        /// <summary>
        /// T0 camera check: dimmed screen, a paper panel with the mother's line, the camera picture on the left and the
        /// three checks, the hold bar, a tip, the keyboard fallback and the start button on the right.
        /// </summary>
        private static CameraCheckScreen BuildCameraCheck(Transform popups, GameObject cameraFeedPrefab)
        {
            var root = New("CameraCheck", popups, typeof(Image));
            Stretch(Rect(root));
            var dim = root.GetComponent<Image>();
            dim.color = new Color(0.03f, 0.04f, 0.07f, 0.92f);
            dim.raycastTarget = true;

            var panel = New("Panel", root.transform);
            Center(Rect(panel), 640f, 380f);
            ArtFrame(panel, TinyArt.Paper, 0.375f).raycastTarget = true;

            var quote = Text(panel.transform, "Quote", "“Tay con chính là tiếng nói của con.”", 14f, ThemeFont.Body, 400,
                ThemeToken.InkMuted, TextAlignmentOptions.Center);
            quote.fontStyle = FontStyles.Italic;
            TopStretch(quote.rectTransform, 28f, 22f, 28f, 20f);
            var title = Text(panel.transform, "Title", "KIỂM TRA CAMERA", 18f, ThemeFont.Body, 800, ThemeToken.Ink,
                TextAlignmentOptions.Center);
            TopStretch(title.rectTransform, 28f, 46f, 28f, 26f);

            if (cameraFeedPrefab != null)
            {
                var feed = FoundationBuilder.PlaceCameraFeed(cameraFeedPrefab, panel.transform, "CameraFeedView", new Vector2(300f, 225f),
                    3f, ThemeToken.InkBorder, 10f);
                TopLeft(feed, 28f, 84f, 300f, 225f);
            }
            else
            {
                Debug.LogWarning("[Game] CameraFeedView prefab missing: the camera check shows no picture");
            }

            var dots = new Image[3];
            var labels = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                float top = 90f + i * 40f;
                var dot = New("Dot" + i, panel.transform, typeof(Image));
                Rounded(dot, ThemeToken.InkMuted, 7f);
                TopLeft(Rect(dot), 348f, top + 5f, 14f, 14f);
                dots[i] = dot.GetComponent<Image>();
                labels[i] = Text(panel.transform, "Check" + i, "…", 12f, ThemeFont.Body, 600, ThemeToken.Ink);
                TopLeft(labels[i].rectTransform, 370f, top, 242f, 34f);
            }
            var bar = New("HoldBar", panel.transform);
            Rounded(bar, ThemeToken.InkBorder, 4f);
            TopLeft(Rect(bar), 370f, 206f, 200f, 8f);
            var fill = New("Fill", bar.transform, typeof(Image));
            Rounded(fill, ThemeToken.Good, 4f);
            var fillImage = fill.GetComponent<Image>();
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillAmount = 0f;
            Stretch(Rect(fill));

            var tip = Text(panel.transform, "Tip", "Đang mở webcam…", 11f, ThemeFont.Body, 400, ThemeToken.InkMuted);
            TopLeft(tip.rectTransform, 348f, 226f, 264f, 60f);
            var fallback = Text(panel.transform, "Fallback",
                "Không có camera? Bấm K để chơi bằng bàn phím (F5 ký đúng · F6 ký sai).", 10f, ThemeFont.Body, 400, ThemeToken.InkMuted);
            TopLeft(fallback.rectTransform, 348f, 284f, 264f, 34f);
            fallback.gameObject.SetActive(false);
            var start = ArtButton(panel.transform, "Start", "Đang kiểm tra…", TinyArt.BigButtonBlue, 0.25f, 34f, 12f, 700);
            TopLeft(Rect(start.gameObject), 348f, 324f, 160f, 34f);

            var screen = root.AddComponent<CameraCheckScreen>();
            var so = new SerializedObject(screen);
            var dotList = so.FindProperty("dots");
            var labelList = so.FindProperty("labels");
            dotList.arraySize = labelList.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                dotList.GetArrayElementAtIndex(i).objectReferenceValue = dots[i];
                labelList.GetArrayElementAtIndex(i).objectReferenceValue = labels[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Assign(screen, "holdFill", fillImage);
            Assign(screen, "tip", tip);
            Assign(screen, "start", start);
            Assign(screen, "startLabel", start.GetComponentInChildren<TextMeshProUGUI>());
            Assign(screen, "fallback", fallback);
            root.SetActive(false);
            return screen;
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
