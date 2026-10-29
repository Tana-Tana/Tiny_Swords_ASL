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
    /// Step 5 of UI_LAYOUT_SPEC §5: Popup_Dialogue (Dialogue.dc.html) with the shared SignChoiceCard prefab, and the
    /// UITest_Dialogue scene (a choice whose sign is not in the book opens the lesson first). Rebuilding overwrites
    /// the files: change the layout here.
    /// </summary>
    public static class DialogueBuilder
    {
        public const string PopupPath = UIAssetSetup.Root + "/Prefabs/Popup_Dialogue.prefab";
        public const string ChoiceCardPath = UIAssetSetup.Root + "/Prefabs/Shared/SignChoiceCard.prefab";
        private const string ScenePath = UIAssetSetup.Root + "/Scenes/UITest_Dialogue.unity";

        // Mockup px per source px.
        private const float PanelScale = 0.375f;
        private const float CardScale = 0.25f;
        private const float RibbonScale = 0.375f;

        private static readonly Color Dim = new Color(20f / 255f, 16f / 255f, 12f / 255f, 0.4f);
        private static readonly Color GroundStandIn = UITheme.Hex("#74A85C");

        [MenuItem("Tools/SignQuest/UI/Build Popup_Dialogue + UITest_Dialogue")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var cameraFeed = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.CameraFeedViewPath);
            var uiRoot = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.UIRootPath);
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.HudPath);
            var keyPrompt = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.KeyPromptPath);
            var toast = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.ToastPath);
            var learn = AssetDatabase.LoadAssetAtPath<GameObject>(LearnSignBuilder.PopupPath);
            if (cameraFeed == null || uiRoot == null || hud == null || keyPrompt == null || toast == null || learn == null)
            {
                Debug.LogError("[UI] Build Foundation, HUD_Explore and Popup_LearnSign first");
                return;
            }

            var card = BuildChoiceCard();
            var popup = BuildPopup(cameraFeed, card);
            BuildTestScene(uiRoot, hud, keyPrompt, toast, learn, popup);
        }

        // ---- SignChoiceCard: glyph + "phím N", meaning; teal frame when recognized ----

        public static GameObject BuildChoiceCard()
        {
            var root = New("SignChoiceCard", null);
            Rect(root).sizeDelta = Px(200f, 70f);
            var art = ArtFrame(root, TinyArt.Paper, CardScale);
            art.raycastTarget = true;
            var highlight = New("Highlight", root.transform);
            Rounded(highlight, ThemeToken.Teal, 10f).raycastTarget = false;
            Stretch(Rect(highlight), -3f, -3f, -3f, -3f);
            Ignore(highlight);
            highlight.transform.SetAsFirstSibling();
            highlight.SetActive(false);
            Box<VerticalLayoutGroup>(root, ArtPadding(TinyArt.Paper, CardScale, 12f, 6f), 2f, TextAnchor.UpperLeft, true);

            var top = New("Top", root.transform);
            Box<HorizontalLayoutGroup>(top, 0f, 0f, 0f, 0f, 6f, TextAnchor.MiddleLeft);
            var glyph = NoWrap(Text(top.transform, "Glyph", "YES", 22f, ThemeFont.Pixel, 700, ThemeToken.Ink));
            Size(glyph.gameObject, 0f, -1f, 1f);
            var key = NoWrap(Text(top.transform, "Key", "phím 1", 10f, ThemeFont.Body, 400, ThemeToken.InkMuted,
                TextAlignmentOptions.Right));
            var meaning = Text(root.transform, "Meaning", "“Con muốn nghe”", 12f, ThemeFont.Body, 400, ThemeToken.Ink);

            var button = root.AddComponent<Button>();
            button.targetGraphic = art;
            var colors = button.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.05f;
            button.colors = colors;

            var view = root.AddComponent<SignChoiceCard>();
            Assign(view, "button", button);
            Assign(view, "glyph", glyph);
            Assign(view, "glyphColor", glyph.GetComponent<ThemeColor>());
            Assign(view, "key", key);
            Assign(view, "meaning", meaning);
            Assign(view, "highlight", highlight);
            return SavePrefab(root, ChoiceCardPath);
        }

        // ---- Popup_Dialogue ----

        public static GameObject BuildPopup(GameObject cameraFeedPrefab, GameObject cardPrefab)
        {
            var root = New("Popup_Dialogue", null);
            Stretch(Rect(root));
            var screen = root.AddComponent<DialogueScreen>();
            SetBool(screen, "hidesHud", true);

            var dim = New("Dim", root.transform);
            Stretch(Rect(dim));
            Flat(dim, Dim, 0f); // raycast target: blocks clicks to the game

            BuildIntro(root.transform, screen);
            BuildDialogueBox(root.transform, screen, cardPrefab);
            BuildCamera(root.transform, screen, cameraFeedPrefab);
            root.SetActive(false);
            return SavePrefab(root, PopupPath);
        }

        // left 24, top 24, width 560: dark card with the gold "NHÂN VẬT MỚI" ribbon.
        private static void BuildIntro(Transform parent, DialogueScreen screen)
        {
            var card = New("IntroCard", parent);
            TopLeft(Rect(card), 24f, 24f, 560f, 160f);
            ArtFrame(card, TinyArt.SpecialPaper, PanelScale);
            Box<VerticalLayoutGroup>(card, ArtPadding(TinyArt.SpecialPaper, PanelScale, 16f, 8f), 6f, TextAnchor.UpperLeft,
                true);
            Fit(card, false, true);

            var header = New("Header", card.transform);
            Box<HorizontalLayoutGroup>(header, 0f, 0f, 0f, 0f, 8f, TextAnchor.MiddleLeft);
            var ribbon = SmallRibbon(header.transform, "Badge", RibbonScale, 6f, TinyArt.SmallRibbonYellow);
            NoWrap(Text(ribbon.transform, "Text", "NHÂN VẬT MỚI", 12f, ThemeFont.Body, 800, ThemeToken.Ink));
            var chapter = NoWrap(Text(header.transform, "Chapter", "Chương 1 · Lễ Chọn Kế Vị", 12f, ThemeFont.Body, 400,
                ThemeToken.Parchment));

            var name = Text(card.transform, "Name", "Pháp sư Lam", 30f, ThemeFont.Body, 800, ThemeToken.Parchment);
            var description = Text(card.transform, "Description",
                "Pháp sư già của lâu đài, người cuối cùng còn nhớ vài ký hiệu cổ.", 13f, ThemeFont.Body, 400,
                ThemeToken.Parchment);

            var chips = New("Chips", card.transform);
            Box<HorizontalLayoutGroup>(chips, 0f, 0f, 0f, 0f, 8f, TextAnchor.MiddleLeft);
            var location = Chip(chips.transform, "Location", "Lâu đài Bình Minh (32, 23)", out _);
            var teaches = Chip(chips.transform, "Teaches", "Dạy chữ A–I", out var teachesChip);

            Assign(screen, "introCard", card);
            Assign(screen, "introChapter", chapter);
            Assign(screen, "introName", name);
            Assign(screen, "introDescription", description);
            Assign(screen, "introLocation", location);
            Assign(screen, "introTeaches", teachesChip);
            Assign(screen, "introTeachesText", teaches);
        }

        private static TextMeshProUGUI Chip(Transform parent, string name, string text, out GameObject chip)
        {
            chip = New(name, parent);
            Rounded(chip, ThemeToken.NightPanelAlt, 6f).raycastTarget = false;
            Box<HorizontalLayoutGroup>(chip, 8f, 8f, 4f, 4f, 0f, TextAnchor.MiddleCenter);
            return NoWrap(Text(chip.transform, "Text", text, 12f, ThemeFont.Body, 400, ThemeToken.Parchment));
        }

        // left 24, bottom 24, 290 high, up to the camera (mockup width 896): portrait + name | quest, line, choices.
        private static void BuildDialogueBox(Transform parent, DialogueScreen screen, GameObject cardPrefab)
        {
            var box = New("DialogueBox", parent);
            BottomStretch(Rect(box), 24f, 24f, 24f + 312f + 24f, 290f);
            ArtFrame(box, TinyArt.Paper, PanelScale);
            Box<HorizontalLayoutGroup>(box, ArtPadding(TinyArt.Paper, PanelScale, 18f, 12f), 20f, TextAnchor.UpperLeft, true);

            var portraitColumn = New("PortraitColumn", box.transform);
            Box<VerticalLayoutGroup>(portraitColumn, 0f, 0f, 0f, 0f, 8f, TextAnchor.UpperCenter);
            Size(portraitColumn, 170f, -1f);
            var frame = New("PortraitFrame", portraitColumn.transform);
            Size(frame, 160f, 190f);
            ArtFrame(frame, TinyArt.BigButtonBlue, 0.25f);
            var portrait = New("Portrait", frame.transform, typeof(Image)).GetComponent<Image>();
            SetArt(portrait, TinyArt.MonkPortrait, 1f);
            portrait.preserveAspect = true;
            Stretch(portrait.rectTransform, 16f, 18f, 16f, 22f);
            var npcName = Text(portraitColumn.transform, "Name", "Pháp sư Lam", 16f, ThemeFont.Body, 800, ThemeToken.Ink,
                TextAlignmentOptions.Top);

            var content = New("Content", box.transform);
            Box<VerticalLayoutGroup>(content, 0f, 0f, 0f, 0f, 12f, TextAnchor.UpperLeft, true);
            Size(content, 0f, -1f, 1f);

            var questRow = New("QuestRow", content.transform);
            Box<HorizontalLayoutGroup>(questRow, 0f, 0f, 0f, 0f, 8f, TextAnchor.UpperLeft);
            var quest = NoWrap(Text(questRow.transform, "Quest", "M05 · Phép đầu tiên", 11f, ThemeFont.Body, 800,
                ThemeToken.InkMutedAlt));
            Size(quest.gameObject, 0f, -1f, 1f);
            var step = NoWrap(Text(questRow.transform, "Step", "2 / 4", 11f, ThemeFont.Body, 800, ThemeToken.InkMutedAlt,
                TextAlignmentOptions.TopRight));

            var line = Text(content.transform, "Line",
                "“Cái cách con nói chuyện bằng tay… Con có muốn nghe ta kể về nó không?”", 20f, ThemeFont.Body, 600,
                ThemeToken.Ink);
            NoWrap(Text(content.transform, "AnswerCaption", "TRẢ LỜI BẰNG KÝ HIỆU", 11f, ThemeFont.Body, 800,
                ThemeToken.InkMutedAlt));

            var row = New("Choices", content.transform);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 10f, TextAnchor.UpperLeft);
            var cards = new SignChoiceCard[DialogueModel.MaxChoices];
            for (int i = 0; i < cards.Length; i++)
            {
                var card = UIBuilder.Instantiate(cardPrefab, row.transform);
                card.name = "Choice" + (i + 1);
                Size(card, 0f, -1f, 1f);
                cards[i] = card.GetComponent<SignChoiceCard>();
            }

            NoWrap(Text(content.transform, "Footer", "Tab xem video mẫu · từ chưa có trong Sổ sẽ mở popup Học ký hiệu mới",
                11f, ThemeFont.Body, 400, ThemeToken.InkMuted));

            Assign(screen, "portrait", portrait);
            Assign(screen, "npcName", npcName);
            Assign(screen, "questRow", questRow);
            Assign(screen, "quest", quest);
            Assign(screen, "step", step);
            Assign(screen, "line", line);
            var serialized = new SerializedObject(screen);
            var list = serialized.FindProperty("choices");
            list.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // right 24, bottom 24, 312×290: medium camera in a wooden frame + "Đưa tay vào khung · chờ tay…".
        private static void BuildCamera(Transform parent, DialogueScreen screen, GameObject cameraFeedPrefab)
        {
            var panel = New("Camera", parent);
            BottomRight(Rect(panel), 24f, 24f, 312f, 290f);
            ArtFrame(panel, TinyArt.WoodTable, PanelScale);
            Box<VerticalLayoutGroup>(panel, ArtPadding(TinyArt.WoodTable, PanelScale), 0f, TextAnchor.UpperLeft, true);

            var feedArea = New("FeedArea", panel.transform);
            Size(feedArea, -1f, 0f, -1f, 1f);
            var feed = FoundationBuilder.PlaceCameraFeed(cameraFeedPrefab, feedArea.transform, "CameraFeedView",
                new Vector2(297f, 230f), 0f, ThemeToken.CamBg, 0f);
            Stretch(feed);
            var label = Outlined(NoWrap(Text(feedArea.transform, "Label", "CAM", 10f, ThemeFont.Body, 800, ThemeToken.Cyan)));
            TopLeft(label.rectTransform, 10f, 8f, 80f, 14f);

            var bar = New("StatusBar", panel.transform);
            Rounded(bar, ThemeToken.NightPanel, 0f).raycastTarget = false;
            Box<HorizontalLayoutGroup>(bar, 12f, 12f, 8f, 8f, 8f, TextAnchor.MiddleLeft);
            var hint = NoWrap(Text(bar.transform, "Hint", "Đưa tay vào khung", 12f, ThemeFont.Body, 400,
                ThemeToken.Parchment));
            Size(hint.gameObject, 0f, -1f, 1f);
            var status = NoWrap(Text(bar.transform, "Status", "chờ tay…", 12f, ThemeFont.Body, 600, ThemeToken.Cyan,
                TextAlignmentOptions.Right));

            Assign(screen, "cameraStatus", status);
        }

        // ---- UITest_Dialogue ----

        private const float OrthoSize = 5f;

        private static void BuildTestScene(GameObject uiRootPrefab, GameObject hudPrefab, GameObject keyPromptPrefab,
            GameObject toastPrefab, GameObject learnPrefab, GameObject dialoguePrefab)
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

            // Invisible point where Pháp sư Lam would stand (mockup NPC at 620, 364).
            var target = new GameObject("NpcTarget").transform;
            target.position = MockupToWorld(640f, 356f) - new Vector3(0f, 0.9f, 0f);

            var uiRoot = UIBuilder.Instantiate(uiRootPrefab, null);
            var hudCanvas = uiRoot.transform.Find("HUDCanvas");
            var popups = uiRoot.transform.Find("PopupCanvas");
            var hud = UIBuilder.Instantiate(hudPrefab, hudCanvas);
            var prompt = UIBuilder.Instantiate(keyPromptPrefab, hudCanvas);
            UIBuilder.Instantiate(toastPrefab, uiRoot.transform.Find("ToastCanvas"));
            var dialogue = UIBuilder.Instantiate(dialoguePrefab, popups);
            var learn = UIBuilder.Instantiate(learnPrefab, popups);

            var controller = new GameObject("UITestDialogue").AddComponent<UITestDialogueController>();
            Assign(controller, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(controller, "keyPrompt", prompt.GetComponent<KeyPrompt>());
            Assign(controller, "target", target);
            Assign(controller, "dialogue", dialogue.GetComponent<DialogueScreen>());
            Assign(controller, "learn", learn.GetComponent<LearnSignScreen>());
            Assign(controller, "library", SignVideoLibraryBuilder.Build());
            Assign(controller, "help", BuildHelp(hudCanvas));

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[UI] Scene written to " + ScenePath);
        }

        private static Vector3 MockupToWorld(float x, float y)
        {
            float halfHeight = OrthoSize, halfWidth = OrthoSize * MockupResolution.x / MockupResolution.y;
            return new Vector3((x / MockupResolution.x * 2f - 1f) * halfWidth,
                (1f - y / MockupResolution.y * 2f) * halfHeight, 0f);
        }

        private static GameObject BuildHelp(Transform hudCanvas)
        {
            var panel = New("TestHelp", hudCanvas);
            Center(Rect(panel), 560f, 200f);
            ArtFrame(panel, TinyArt.SpecialPaper, PanelScale);
            var pad = ArtPadding(TinyArt.SpecialPaper, PanelScale, 14f, 8f);
            var text = Text(panel.transform, "Text",
                "<b>UITEST DIALOGUE</b>  (F1 ẩn/hiện)\n" +
                "E · nói chuyện với Pháp sư Lam (lần đầu: thẻ NHÂN VẬT MỚI)\n" +
                "1 / 2 / 3 · chọn câu trả lời     H · giả lập model đang thấy lựa chọn kế\n" +
                "NO chưa có trong Sổ → mở bài học trước (1 · ký đúng ×3)\n" +
                "Esc · rời hội thoại / bài học     R · quên NO, gặp lại lần đầu",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, pad.x, pad.y, pad.z, pad.w);
            panel.SetActive(false);
            return panel;
        }
    }
}
