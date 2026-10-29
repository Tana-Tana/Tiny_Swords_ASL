using SignQuest.UI.TestScenes;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static SignQuest.UI.Editor.UIBuilder;

namespace SignQuest.UI.Editor
{
    /// <summary>
    /// Step 7b of UI_LAYOUT_SPEC §5: Popup_Shrine (Shrine.dc.html), reusing SignChoiceCard and CameraFeedView, and the
    /// UITest_Shrine scene. Rebuilding overwrites the files: change the layout here.
    /// </summary>
    public static class ShrineBuilder
    {
        public const string PopupPath = UIAssetSetup.Root + "/Prefabs/Popup_Shrine.prefab";
        private const string ScenePath = UIAssetSetup.Root + "/Scenes/UITest_Shrine.unity";

        // Mockup px per source px.
        private const float PanelScale = 0.375f;
        private const float CardScale = 0.25f;

        private const int PrebuiltStats = 6;

        private static readonly Color GroundStandIn = UITheme.Hex("#4F6A4A");

        [MenuItem("Tools/SignQuest/UI/Build Popup_Shrine + UITest_Shrine")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var cameraFeed = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.CameraFeedViewPath);
            var uiRoot = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.UIRootPath);
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.HudPath);
            var keyPrompt = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.KeyPromptPath);
            var toast = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.ToastPath);
            var card = AssetDatabase.LoadAssetAtPath<GameObject>(DialogueBuilder.ChoiceCardPath);
            if (cameraFeed == null || uiRoot == null || hud == null || keyPrompt == null || toast == null || card == null)
            {
                Debug.LogError("[UI] Build Foundation, HUD_Explore and Popup_Dialogue first");
                return;
            }

            var popup = BuildPopup(cameraFeed, card);
            BuildTestScene(uiRoot, hud, keyPrompt, toast, popup);
        }

        // ---- Popup_Shrine ----

        public static GameObject BuildPopup(GameObject cameraFeedPrefab, GameObject cardPrefab)
        {
            var root = New("Popup_Shrine", null);
            Stretch(Rect(root));
            var screen = root.AddComponent<ShrineScreen>();
            SetBool(screen, "hidesHud", true); // has its own small camera

            var dim = New("Dim", root.transform, typeof(Image));
            Stretch(Rect(dim));
            Themed(dim.GetComponent<Image>(), ThemeToken.Overlay); // raycast target: blocks clicks to the game

            // top 70, centered, width 820, padding 26 30, gap 16; height follows the content.
            var panel = New("Panel", root.transform);
            TopCenter(Rect(panel), 70f, 820f, 560f);
            ArtFrame(panel, TinyArt.Paper, PanelScale);
            Box<VerticalLayoutGroup>(panel, ArtPadding(TinyArt.Paper, PanelScale, 30f, 24f), 16f, TextAnchor.UpperLeft, true);
            Fit(panel, false, true);

            BuildHeader(panel.transform, screen);
            BuildSummary(panel.transform, screen);
            BuildAnswers(panel.transform, screen, cameraFeedPrefab, cardPrefab);
            root.SetActive(false);
            return SavePrefab(root, PopupPath);
        }

        // "ĐỀN GHI NHỚ · (27, 30)" | "Kích hoạt bằng chữ E · 91", then the 34px title.
        private static void BuildHeader(Transform parent, ShrineScreen screen)
        {
            var row = New("HeaderRow", parent);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 8f, TextAnchor.LowerLeft);
            var header = NoWrap(Text(row.transform, "Header", "ĐỀN GHI NHỚ · (27, 30)", 12f, ThemeFont.Body, 800,
                ThemeToken.InkMutedAlt));
            Size(header.gameObject, 0f, -1f, 1f);

            var activation = New("Activation", row.transform);
            Box<HorizontalLayoutGroup>(activation, 0f, 0f, 0f, 0f, 4f, TextAnchor.LowerRight);
            NoWrap(Text(activation.transform, "Caption", "Kích hoạt bằng chữ", 12f, ThemeFont.Body, 400, ThemeToken.InkMuted));
            var glyph = NoWrap(Text(activation.transform, "Glyph", "E", 16f, ThemeFont.Pixel, 700, ThemeToken.Teal));
            var score = NoWrap(Text(activation.transform, "Score", "· 91", 12f, ThemeFont.Body, 800, ThemeToken.Good));

            var title = Text(parent, "Title", "Đã lưu tiến trình", 34f, ThemeFont.Body, 800, ThemeToken.Ink);

            Assign(screen, "header", header);
            Assign(screen, "activation", activation);
            Assign(screen, "activationGlyph", glyph);
            Assign(screen, "activationScore", score);
            Assign(screen, "activationScoreColor", score.GetComponent<ThemeColor>());
            Assign(screen, "title", title);
        }

        // 3×2 grid, gap 10: caption 11/800 + value 15/800 on paper; "CẦN ÔN" framed red. Then the note.
        private static void BuildSummary(Transform parent, ShrineScreen screen)
        {
            var grid = New("Summary", parent);
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.spacing = Px(10f, 10f);
            layout.cellSize = Px(247f, 62f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            grid.AddComponent<FlexibleGridColumns>();

            string[] captions = { "QUEST", "SỔ KÝ HIỆU", "ẤN", "RƯƠNG ĐÃ MỞ", "LEVEL · COIN", "CẦN ÔN" };
            string[] values = { "M07 · Goblin ở bìa làng", "12 chữ · 13 từ", "0 / 5", "3 / 19", "Lv 3 · 145 coin", "6 ký hiệu" };
            var serialized = new SerializedObject(screen);
            var list = serialized.FindProperty("stats");
            list.arraySize = PrebuiltStats;
            for (int i = 0; i < PrebuiltStats; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue =
                    StatCard(grid.transform, i == 0 ? "Stat" : $"Stat ({i})", captions[i], values[i], i == 5);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var note = Text(parent, "Note",
                "Không lưu vị trí: lần sau Pim thức dậy ở nhà Bà Vú. Log học được ghi liên tục, không phụ thuộc save.", 13f,
                ThemeFont.Body, 400, ThemeToken.InkMuted);
            Assign(screen, "note", note);
        }

        private static ShrineStatCard StatCard(Transform parent, string name, string caption, string value, bool warn)
        {
            var card = New(name, parent);
            ArtFrame(card, TinyArt.Paper, CardScale);
            var rim = New("WarnRim", card.transform);
            Rounded(rim, ThemeToken.HpRed, 10f).raycastTarget = false;
            Stretch(Rect(rim), -3f, -3f, -3f, -3f);
            Ignore(rim);
            rim.transform.SetAsFirstSibling();
            rim.SetActive(warn);
            Box<VerticalLayoutGroup>(card, ArtPadding(TinyArt.Paper, CardScale, 14f, 8f), 2f, TextAnchor.MiddleLeft, true);
            var captionText = NoWrap(Text(card.transform, "Caption", caption, 11f, ThemeFont.Body, 800,
                warn ? ThemeToken.HpRed : ThemeToken.InkMutedAlt));
            var valueText = NoWrap(Text(card.transform, "Value", value, 15f, ThemeFont.Body, 800, ThemeToken.Ink));
            valueText.overflowMode = TextOverflowModes.Ellipsis;

            var view = card.AddComponent<ShrineStatCard>();
            Assign(view, "caption", captionText);
            Assign(view, "captionColor", captionText.GetComponent<ThemeColor>());
            Assign(view, "value", valueText);
            Assign(view, "warnRim", rim);
            return view;
        }

        // THANK-YOU | GOODBYE (shared SignChoiceCard, flex 1) | small camera 180×96.
        private static void BuildAnswers(Transform parent, ShrineScreen screen, GameObject cameraFeedPrefab,
            GameObject cardPrefab)
        {
            var row = New("Answers", parent);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 12f, TextAnchor.UpperLeft, true);

            string[] glyphs = { "THANK-YOU", "GOODBYE" };
            var cards = new SignChoiceCard[glyphs.Length];
            for (int i = 0; i < glyphs.Length; i++)
            {
                var card = UIBuilder.Instantiate(cardPrefab, row.transform);
                card.name = "Choice" + (i + 1);
                Size(card, 0f, -1f, 1f);
                cards[i] = card.GetComponent<SignChoiceCard>();
            }

            var camera = New("Camera", row.transform);
            Size(camera, 180f, 96f);
            var feed = FoundationBuilder.PlaceCameraFeed(cameraFeedPrefab, camera.transform, "CameraFeedView",
                new Vector2(180f, 96f), 3f, ThemeToken.InkBorder, 10f);
            Stretch(feed);
            var label = Outlined(NoWrap(Text(camera.transform, "Label", "CAM", 9f, ThemeFont.Body, 800, ThemeToken.Cyan)));
            TopLeft(label.rectTransform, 8f, 5f, 60f, 12f);

            var serialized = new SerializedObject(screen);
            var list = serialized.FindProperty("choices");
            list.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- UITest_Shrine ----

        private const float OrthoSize = 5f;

        private static void BuildTestScene(GameObject uiRootPrefab, GameObject hudPrefab, GameObject keyPromptPrefab,
            GameObject toastPrefab, GameObject shrinePrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera", typeof(Camera));
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = OrthoSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = GroundStandIn; // flat stand-in for the game behind the UI
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var service = new GameObject("CameraFeedService").AddComponent<CameraFeedService>();
            SetEnum(service, "mode", (int)CameraFeedMode.Fake);

            // Invisible point where the shrine would stand (a little below the center).
            var target = new GameObject("ShrineTarget").transform;
            target.position = new Vector3(0f, -0.5f, 0f);

            var uiRoot = UIBuilder.Instantiate(uiRootPrefab, null);
            var hudCanvas = uiRoot.transform.Find("HUDCanvas");
            var hud = UIBuilder.Instantiate(hudPrefab, hudCanvas);
            var prompt = UIBuilder.Instantiate(keyPromptPrefab, hudCanvas);
            var toastCanvas = uiRoot.transform.Find("ToastCanvas");
            UIBuilder.Instantiate(toastPrefab, toastCanvas);
            var shrine = UIBuilder.Instantiate(shrinePrefab, uiRoot.transform.Find("PopupCanvas"));

            var controller = new GameObject("UITestShrine").AddComponent<UITestShrineController>();
            Assign(controller, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(controller, "keyPrompt", prompt.GetComponent<KeyPrompt>());
            Assign(controller, "target", target);
            Assign(controller, "shrine", shrine.GetComponent<ShrineScreen>());
            Assign(controller, "help", BuildHelp(toastCanvas));

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[UI] Scene written to " + ScenePath);
        }

        private static GameObject BuildHelp(Transform canvas)
        {
            var panel = New("TestHelp", canvas);
            Center(Rect(panel), 520f, 150f);
            ArtFrame(panel, TinyArt.SpecialPaper, PanelScale);
            var pad = ArtPadding(TinyArt.SpecialPaper, PanelScale, 14f, 8f);
            var text = Text(panel.transform, "Text",
                "<b>UITEST SHRINE</b>  (F1 ẩn/hiện)\n" +
                "E · ký chữ E ở đền (giả lập điểm 91) → lưu, mở popup\n" +
                "1 · THANK-YOU (tiếp tục)   2 · GOODBYE (lưu và thoát)\n" +
                "H · giả lập model đang thấy lựa chọn kế     Esc · đóng",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, pad.x, pad.y, pad.z, pad.w);
            panel.SetActive(false);
            return panel;
        }
    }
}
