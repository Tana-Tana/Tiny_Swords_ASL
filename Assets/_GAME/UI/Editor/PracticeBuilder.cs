using SignQuest.UI.TestScenes;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;
using static SignQuest.UI.Editor.UIBuilder;

namespace SignQuest.UI.Editor
{
    /// <summary>
    /// Step 6b of UI_LAYOUT_SPEC §5: Popup_Practice (Station.dc.html), reusing SignVideoView, AttemptDots, HintPanel and
    /// CameraFeedView, and the UITest_Practice scene (station round on P, single sign from the Sign Book).
    /// Rebuilding overwrites the files: change the layout here.
    /// </summary>
    public static class PracticeBuilder
    {
        public const string PopupPath = UIAssetSetup.Root + "/Prefabs/Popup_Practice.prefab";
        private const string ScenePath = UIAssetSetup.Root + "/Scenes/UITest_Practice.unity";
        private const string TestVideoFront = UIAssetSetup.Root + "/TestScenes/Videos/TestSign_HUNGRY.webm";
        private const string TestVideoAngle = UIAssetSetup.Root + "/TestScenes/Videos/TestSign_HUNGRY_45.webm";

        // Mockup px per source px.
        private const float PanelScale = 0.375f;
        private const float ChipScale = 0.25f;
        private const float ButtonScale = 0.25f;
        private const float BarScale = 0.5f;

        /// <summary>Turn cells made per phase; the pool clones more for longer phases.</summary>
        private const int PrebuiltTurns = 4;
        private const int PrebuiltConfusables = 4;
        private const int PrebuiltSeenIn = 3;

        private static readonly Color GroundStandIn = UITheme.Hex("#5E8A50");

        [MenuItem("Tools/SignQuest/UI/Build Popup_Practice + UITest_Practice")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var cameraFeed = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.CameraFeedViewPath);
            var uiRoot = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.UIRootPath);
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.HudPath);
            var toast = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.ToastPath);
            var video = AssetDatabase.LoadAssetAtPath<GameObject>(LearnSignBuilder.VideoViewPath);
            var dots = AssetDatabase.LoadAssetAtPath<GameObject>(LearnSignBuilder.AttemptDotsPath);
            var hint = AssetDatabase.LoadAssetAtPath<GameObject>(EncounterBuilder.HintPanelPath);
            var book = AssetDatabase.LoadAssetAtPath<GameObject>(SignBookBuilder.PopupPath);
            if (cameraFeed == null || uiRoot == null || hud == null || toast == null || video == null || dots == null ||
                hint == null || book == null)
            {
                Debug.LogError("[UI] Build Foundation, HUD_Explore, Popup_Encounter, Popup_LearnSign and Popup_SignBook first");
                return;
            }

            var popup = BuildPopup(cameraFeed, video, dots, hint);
            BuildTestScene(uiRoot, hud, toast, book, popup);
        }

        // ---- Popup_Practice ----

        public static GameObject BuildPopup(GameObject cameraFeedPrefab, GameObject videoPrefab, GameObject dotsPrefab,
            GameObject hintPrefab)
        {
            var root = New("Popup_Practice", null);
            Stretch(Rect(root));
            var screen = root.AddComponent<PracticeScreen>();
            SetBool(screen, "hidesHud", true);

            var background = New("Background", root.transform);
            Stretch(Rect(background));
            Rounded(background, ThemeToken.Night, 0f); // raycast target: blocks clicks to the game

            BuildTopBar(root.transform, screen);
            BuildPhaseBar(root.transform, screen);
            BuildLeftColumn(root.transform, screen, videoPrefab, hintPrefab);
            BuildCenter(root.transform, screen, cameraFeedPrefab);
            BuildRightColumn(root.transform, screen, dotsPrefab);
            root.SetActive(false);
            return SavePrefab(root, PopupPath);
        }

        // left/right 24, top 16, 44 high: "← Sổ", title, subtitle, daily cap chip, close.
        private static void BuildTopBar(Transform parent, PracticeScreen screen)
        {
            var bar = New("TopBar", parent);
            TopStretch(Rect(bar), 24f, 16f, 24f, 44f);
            Box<HorizontalLayoutGroup>(bar, 0f, 0f, 0f, 0f, 14f, TextAnchor.MiddleLeft);

            var back = ArtButton(bar.transform, "Back", "← Sổ", TinyArt.BigButtonBlue, ButtonScale, 36f);
            var title = Outlined(NoWrap(Text(bar.transform, "Title", "TRẠM LUYỆN TẬP", 22f, ThemeFont.Body, 800,
                ThemeToken.Gold)));
            // Takes what is left, so narrow screens cut the subtitle instead of pushing the chip out.
            var subtitle = NoWrap(Text(bar.transform, "Subtitle", "Làng (33, 37) · lượt luyện hôm nay, chỉ lấy từ Sổ", 12f,
                ThemeFont.Body, 400, ThemeToken.Parchment));
            subtitle.overflowMode = TextOverflowModes.Ellipsis;
            Size(subtitle.gameObject, 0f, -1f, 1f);

            var chip = New("Daily", bar.transform);
            Panel(chip, ThemeToken.NightPanelAlt, 999f, 2f, ThemeToken.Slate);
            SetRadius(chip.GetComponent<Image>(), 999f, new Vector2(260f, 28f));
            SetRadius(chip.transform.Find("Fill").GetComponent<Image>(), 999f, new Vector2(256f, 24f));
            Box<HorizontalLayoutGroup>(chip, 2f + 12f, 2f + 12f, 2f + 4f, 2f + 4f, 0f, TextAnchor.MiddleCenter);
            var daily = NoWrap(Text(chip.transform, "Text", "Hôm nay EXP 90/150 · coin 24/40", 12f, ThemeFont.Body, 400,
                ThemeToken.Parchment));

            var close = New("Close", bar.transform);
            Size(close, 36f, 36f);
            var closeImage = close.AddComponent<Image>();
            SetArt(closeImage, TinyArt.CloseIcon, 1f);
            closeImage.preserveAspect = true;
            closeImage.raycastTarget = true;
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = closeImage;

            Assign(screen, "backButton", back);
            Assign(screen, "title", title);
            Assign(screen, "subtitle", subtitle);
            Assign(screen, "daily", daily);
            Assign(screen, "closeButton", closeButton);
        }

        // top 66, gap 6: Khởi động · Ôn điểm yếu · Ôn đến hạn · Kiểm tra nhanh; each turn a 7px cell, label below.
        private static void BuildPhaseBar(Transform parent, PracticeScreen screen)
        {
            var bar = New("PhaseBar", parent);
            TopStretch(Rect(bar), 24f, 66f, 24f, 30f);
            Box<HorizontalLayoutGroup>(bar, 0f, 0f, 0f, 0f, 6f, TextAnchor.UpperLeft);

            string[] names = { "Khởi động", "Ôn điểm yếu", "Ôn đến hạn", "Kiểm tra nhanh" };
            int[] turns = { 2, 4, 2, 2 };
            var serialized = new SerializedObject(screen);
            var list = serialized.FindProperty("phases");
            list.arraySize = names.Length;
            for (int p = 0; p < names.Length; p++)
            {
                var phase = New("Phase" + p, bar.transform);
                var element = Size(phase, 0f, -1f, turns[p]);
                element.minWidth = 0f;
                Box<VerticalLayoutGroup>(phase, 0f, 0f, 0f, 0f, 3f, TextAnchor.UpperLeft, true);
                var cells = New("Turns", phase.transform);
                // No stretchCross: it would make the row flexible in height and the phase grow to the bar's 30px.
                Box<HorizontalLayoutGroup>(cells, 0f, 0f, 0f, 0f, 3f, TextAnchor.UpperLeft);
                Size(cells, -1f, 7f);
                var refs = list.GetArrayElementAtIndex(p);
                var turnList = refs.FindPropertyRelative("turns");
                turnList.arraySize = PrebuiltTurns;
                for (int t = 0; t < PrebuiltTurns; t++)
                {
                    var cell = New(t == 0 ? "Turn" : $"Turn ({t})", cells.transform);
                    Rounded(cell, ThemeToken.Slate, 2f).raycastTarget = false;
                    Size(cell, 0f, 7f, 1f);
                    cell.SetActive(t < turns[p]);
                    turnList.GetArrayElementAtIndex(t).objectReferenceValue = cell.GetComponent<ThemeColor>();
                }
                var label = NoWrap(Text(phase.transform, "Label", names[p], 11f, ThemeFont.Body, 600,
                    p == 1 ? ThemeToken.Gold : ThemeToken.Parchment));
                refs.FindPropertyRelative("element").objectReferenceValue = element;
                refs.FindPropertyRelative("label").objectReferenceValue = label;
                refs.FindPropertyRelative("labelColor").objectReferenceValue = label.GetComponent<ThemeColor>();
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assign(screen, "phaseBar", bar);
        }

        // left 24, top 104, width 300, gap 10: sign card, sample video (236 high, 4 buttons in a row), hint.
        private static void BuildLeftColumn(Transform parent, PracticeScreen screen, GameObject videoPrefab,
            GameObject hintPrefab)
        {
            var column = New("LeftColumn", parent);
            ColumnLeft(Rect(column), 24f, 104f, 300f, 24f);
            Box<VerticalLayoutGroup>(column, 0f, 0f, 0f, 0f, 10f, TextAnchor.UpperLeft, true);

            var card = New("SignCard", column.transform);
            ArtFrame(card, TinyArt.Paper, PanelScale);
            Box<HorizontalLayoutGroup>(card, ArtPadding(TinyArt.Paper, PanelScale, 14f, 8f), 12f, TextAnchor.MiddleLeft);
            var glyph = NoWrap(Text(card.transform, "Glyph", "T", 72f, ThemeFont.Pixel, 700, ThemeToken.Ink,
                TextAlignmentOptions.Center));
            var glyphElement = Size(glyph.gameObject, 64f, -1f);
            var info = New("Info", card.transform);
            Box<VerticalLayoutGroup>(info, 0f, 0f, 0f, 0f, 4f, TextAnchor.MiddleLeft);
            Size(info, 0f, -1f, 1f);
            var badges = New("Badges", info.transform);
            Box<HorizontalLayoutGroup>(badges, 0f, 0f, 0f, 0f, 6f, TextAnchor.MiddleLeft);
            var kind = Badge(badges.transform, "Kind", "CHỮ CÁI", ThemeToken.Ink, ThemeToken.Parchment);
            var medal = Badge(badges.transform, "Medal", "ĐỒNG", ThemeToken.MedalBronze, ThemeToken.Ink);
            var learnedAt = Text(info.transform, "LearnedAt", "Học ở Học Viện Lâu đài", 12f, ThemeFont.Body, 400,
                ThemeToken.Ink);
            var confused = Text(info.transform, "Confused", "Hay nhầm thành S (2 lần)", 11f, ThemeFont.Body, 800,
                ThemeToken.HpRed);

            // Shared video view, re-shaped for this column: 236 high, the four buttons in one row.
            var video = UIBuilder.Instantiate(videoPrefab, column.transform);
            Size(video.transform.Find("VideoBox").gameObject, -1f, 236f);
            var grid = video.transform.Find("Buttons").GetComponent<GridLayoutGroup>();
            grid.constraintCount = 4;
            grid.cellSize = Px(70f, 40f);
            grid.gameObject.AddComponent<FlexibleGridColumns>();
            video.transform.Find("Buttons/Angle/Label").GetComponent<TMP_Text>().text = "45°";

            var hint = UIBuilder.Instantiate(hintPrefab, column.transform);
            SetBool(hint.GetComponent<HintPanel>(), "offerVideo", false);

            Assign(screen, "glyph", glyph);
            Assign(screen, "glyphElement", glyphElement);
            var serialized = new SerializedObject(screen);
            var sizes = serialized.FindProperty("glyphSizes");
            sizes.arraySize = 3;
            sizes.GetArrayElementAtIndex(0).floatValue = Px(72f);
            sizes.GetArrayElementAtIndex(1).floatValue = Px(30f);
            sizes.GetArrayElementAtIndex(2).floatValue = Px(22f);
            serialized.FindProperty("letterGlyphWidth").floatValue = Px(64f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assign(screen, "kindBadge", kind);
            Assign(screen, "medalBadge", medal.transform.parent.GetComponent<Image>());
            Assign(screen, "medalBadgeColor", medal.transform.parent.GetComponent<ThemeColor>());
            Assign(screen, "medalText", medal);
            Assign(screen, "medalTextColor", medal.GetComponent<ThemeColor>());
            Assign(screen, "learnedAt", learnedAt);
            Assign(screen, "confused", confused);
            Assign(screen, "video", video.GetComponent<SignVideoView>());
            Assign(screen, "hint", hint.GetComponent<HintPanel>());
        }

        private static TextMeshProUGUI Badge(Transform parent, string name, string text, ThemeToken background,
            ThemeToken color)
        {
            var badge = New(name, parent);
            Rounded(badge, background, 4f).raycastTarget = false;
            Box<HorizontalLayoutGroup>(badge, 6f, 6f, 2f, 2f, 0f, TextAnchor.MiddleCenter);
            return NoWrap(Text(badge.transform, "Text", text, 10f, ThemeFont.Body, 800, color));
        }

        // Between the columns (left 338, right 308), top 104, bottom 24: camera (fills), then the last attempt.
        private static void BuildCenter(Transform parent, PracticeScreen screen, GameObject cameraFeedPrefab)
        {
            var center = New("Center", parent);
            Stretch(Rect(center), 24f + 300f + 14f, 104f, 24f + 270f + 14f, 24f);
            Box<VerticalLayoutGroup>(center, 0f, 0f, 0f, 0f, 10f, TextAnchor.UpperLeft, true);

            var camera = New("Camera", center.transform);
            Size(camera, -1f, 0f, -1f, 1f);
            ArtFrame(camera, TinyArt.WoodTable, PanelScale);
            var pad = ArtPadding(TinyArt.WoodTable, PanelScale);
            var feed = FoundationBuilder.PlaceCameraFeed(cameraFeedPrefab, camera.transform, "CameraFeedView",
                new Vector2(620f, 480f), 3f, ThemeToken.Cyan, 6f);
            Stretch(feed, pad.x, pad.y, pad.z, pad.w);
            var info = Outlined(NoWrap(Text(camera.transform, "Info", "CAM · mirror · 30 fps", 11f, ThemeFont.Body, 800,
                ThemeToken.Cyan)));
            TopLeft(info.rectTransform, pad.x + 12f, pad.y + 10f, 240f, 16f);

            // Bottom left: "Giữ tay" timer; bottom right: the model's best guess and the runner-up.
            var hold = New("Hold", camera.transform);
            BottomLeft(Rect(hold), pad.x + 12f, pad.w + 12f, 300f, 34f);
            ArtFrame(hold, TinyArt.Paper, ChipScale);
            Box<HorizontalLayoutGroup>(hold, ArtPadding(TinyArt.Paper, ChipScale, 14f, 6f), 10f, TextAnchor.MiddleLeft);
            Fit(hold, true, true);
            NoWrap(Text(hold.transform, "Caption", "Giữ tay", 11f, ThemeFont.Body, 600, ThemeToken.Ink));
            var holdBar = ArtBar(hold.transform, "Bar", TinyArt.SmallBarBase, BarScale, out _, out var holdFill);
            Size(holdBar, 120f, ArtSize(TinyArt.SmallBarBase, BarScale).y);
            Rounded(holdFill.gameObject, ThemeToken.Teal, 0f).raycastTarget = false;
            var holdText = NoWrap(Text(hold.transform, "Value", "0,28 / 0,4 s", 11f, ThemeFont.Body, 400, ThemeToken.Ink));

            var guess = New("Guess", camera.transform);
            BottomRight(Rect(guess), pad.z + 12f, pad.w + 12f, 180f, 40f);
            ArtFrame(guess, TinyArt.Paper, ChipScale);
            Box<HorizontalLayoutGroup>(guess, ArtPadding(TinyArt.Paper, ChipScale, 14f, 4f), 8f, TextAnchor.MiddleLeft);
            Fit(guess, true, true);
            var top = NoWrap(Text(guess.transform, "Top", "T", 24f, ThemeFont.Pixel, 700, ThemeToken.Ink));
            var second = NoWrap(Text(guess.transform, "Second", "top-2: S 0,08", 11f, ThemeFont.Body, 400, ThemeToken.Ink));

            var last = New("LastAttempt", center.transform);
            ArtFrame(last, TinyArt.Paper, PanelScale);
            Box<HorizontalLayoutGroup>(last, ArtPadding(TinyArt.Paper, PanelScale, 14f, 8f), 14f, TextAnchor.MiddleLeft);
            var seen = New("Seen", last.transform);
            Box<VerticalLayoutGroup>(seen, 0f, 0f, 0f, 0f, 0f, TextAnchor.MiddleCenter);
            Size(seen, 66f, -1f);
            NoWrap(Text(seen.transform, "Caption", "LẦN TRƯỚC", 10f, ThemeFont.Body, 800, ThemeToken.InkMutedAlt));
            var lastGlyph = NoWrap(Text(seen.transform, "Glyph", "S", 30f, ThemeFont.Pixel, 700, ThemeToken.HpRed));
            var feedback = Text(last.transform, "Feedback",
                "Model thấy <b>S</b>: ngón cái đang vắt ngang. Đẩy ngón cái lên giữa hai ngón đầu.", 13f, ThemeFont.Body,
                400, ThemeToken.Ink);
            Size(feedback.gameObject, 0f, -1f, 1f);
            var report = ArtButton(last.transform, "Report", "Model nhận sai?", TinyArt.BigButtonBlue, ButtonScale, 40f);
            var skip = ArtButton(last.transform, "Skip", "Bỏ qua", TinyArt.BigButtonBlue, ButtonScale, 40f);

            Assign(screen, "cameraInfo", info);
            Assign(screen, "holdFill", holdFill);
            Assign(screen, "holdText", holdText);
            Assign(screen, "guess", guess);
            Assign(screen, "topGlyph", top);
            Assign(screen, "secondGuess", second);
            Assign(screen, "lastGlyph", lastGlyph);
            Assign(screen, "lastGlyphColor", lastGlyph.GetComponent<ThemeColor>());
            Assign(screen, "feedback", feedback);
            Assign(screen, "reportButton", report);
            Assign(screen, "skipButton", skip);
        }

        // right 24, top 104, bottom 24, width 270, gap 10: how to sign it, progress, where it is met (fills).
        private static void BuildRightColumn(Transform parent, PracticeScreen screen, GameObject dotsPrefab)
        {
            var column = New("RightColumn", parent);
            ColumnRight(Rect(column), 24f, 104f, 270f, 24f);
            Box<VerticalLayoutGroup>(column, 0f, 0f, 0f, 0f, 10f, TextAnchor.UpperLeft, true);

            var howTo = PaperPanel(column.transform, "HowTo");
            Caption(howTo.transform, "Caption", "CÁCH KÝ");
            var handshape = Text(howTo.transform, "Handshape", "<b>Hình tay:</b> nắm tay, ngón cái kẹp giữa trỏ và giữa",
                12f, ThemeFont.Body, 400, ThemeToken.Ink);
            var location = Text(howTo.transform, "Location", "<b>Vị trí:</b> trước ngực", 12f, ThemeFont.Body, 400,
                ThemeToken.Ink);
            location.gameObject.SetActive(false);
            var movement = Text(howTo.transform, "Movement", "<b>Chuyển động:</b> không, giữ yên", 12f, ThemeFont.Body, 400,
                ThemeToken.Ink);
            var confusablesCaption = Caption(howTo.transform, "ConfusablesCaption", "DỄ NHẦM VỚI");
            var chips = New("Confusables", howTo.transform);
            Box<HorizontalLayoutGroup>(chips, 0f, 0f, 0f, 0f, 6f, TextAnchor.MiddleLeft);
            string[] glyphs = { "S", "A", "M", "N" };
            var serialized = new SerializedObject(screen);
            var chipList = serialized.FindProperty("confusables");
            chipList.arraySize = PrebuiltConfusables;
            for (int i = 0; i < PrebuiltConfusables; i++)
            {
                var chip = New(i == 0 ? "Chip" : $"Chip ({i})", chips.transform);
                Panel(chip, ThemeToken.White, 6f, 2f, i == 0 ? ThemeToken.HpRed : ThemeToken.InkBorder);
                Box<HorizontalLayoutGroup>(chip, 2f + 8f, 2f + 8f, 2f, 2f, 0f, TextAnchor.MiddleCenter);
                NoWrap(Text(chip.transform, "Glyph", glyphs[i], 18f, ThemeFont.Pixel, 700, ThemeToken.Ink));
                chipList.GetArrayElementAtIndex(i).objectReferenceValue = chip.GetComponent<ThemeColor>();
            }

            var progress = PaperPanel(column.transform, "Progress");
            var header = New("Header", progress.transform);
            Box<HorizontalLayoutGroup>(header, 0f, 0f, 0f, 0f, 8f, TextAnchor.LowerLeft);
            var nextMedal = Caption(header.transform, "NextMedal", "TỚI BẠC");
            Size(nextMedal.gameObject, 0f, -1f, 1f);
            var mastery = NoWrap(Text(header.transform, "Mastery", "M = 61", 11f, ThemeFont.Body, 400, ThemeToken.Ink,
                TextAlignmentOptions.BottomRight));
            var correctFill = ProgressRow(progress.transform, "Correct", "Lượt đúng", "7/15", 0.47f, ThemeToken.Teal,
                out var correctText);
            var accuracyFill = ProgressRow(progress.transform, "Accuracy", "Chính xác", "58/70", 0.83f, ThemeToken.HintBorder,
                out var accuracyText);
            Caption(progress.transform, "RecentCaption", "10 LẦN GẦN NHẤT");
            var dots = UIBuilder.Instantiate(dotsPrefab, progress.transform);
            ShrinkDots(dots, 20f, 3f, 11f);
            var legend = New("Legend", progress.transform);
            Box<HorizontalLayoutGroup>(legend, 0f, 0f, 0f, 0f, 10f, TextAnchor.MiddleLeft);
            LegendItem(legend.transform, "Ok", "đúng", AttemptDots.FillColor(AttemptResult.Ok));
            LegendItem(legend.transform, "Wrong", "sai", AttemptDots.FillColor(AttemptResult.Wrong));
            LegendItem(legend.transform, "Unsure", "không chắc", AttemptDots.FillColor(AttemptResult.Uncertain));

            var where = PaperPanel(column.transform, "SeenIn");
            Size(where, -1f, 0f, -1f, 1f);
            Caption(where.transform, "Caption", "GẶP TRONG GAME");
            string[] places = { "Quái: goblin trại (35, 27)", "Rương Chữ sau nhà (31, 39)", "Cửa rune D1" };
            var placeList = serialized.FindProperty("seenIn");
            placeList.arraySize = PrebuiltSeenIn;
            for (int i = 0; i < PrebuiltSeenIn; i++)
            {
                var chip = New(i == 0 ? "Place" : $"Place ({i})", where.transform);
                var image = Rounded(chip, ThemeToken.ParchmentDark, 6f);
                image.raycastTarget = false;
                Box<HorizontalLayoutGroup>(chip, 8f, 8f, 5f, 5f, 0f, TextAnchor.MiddleLeft);
                var place = Text(chip.transform, "Text", places[i], 12f, ThemeFont.Body, 400, ThemeToken.Ink);
                Size(place.gameObject, 0f, -1f, 1f);
                placeList.GetArrayElementAtIndex(i).objectReferenceValue = image;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assign(screen, "handshape", handshape);
            Assign(screen, "location", location);
            Assign(screen, "movement", movement);
            Assign(screen, "confusablesCaption", confusablesCaption.gameObject);
            Assign(screen, "nextMedal", nextMedal);
            Assign(screen, "mastery", mastery);
            Assign(screen, "correctFill", correctFill);
            Assign(screen, "correctText", correctText);
            Assign(screen, "accuracyFill", accuracyFill);
            Assign(screen, "accuracyText", accuracyText);
            Assign(screen, "recent", dots.GetComponent<AttemptDots>());
        }

        private static GameObject PaperPanel(Transform parent, string name)
        {
            var panel = New(name, parent);
            ArtFrame(panel, TinyArt.Paper, PanelScale);
            Box<VerticalLayoutGroup>(panel, ArtPadding(TinyArt.Paper, PanelScale, 14f, 8f), 6f, TextAnchor.UpperLeft, true);
            return panel;
        }

        private static TextMeshProUGUI Caption(Transform parent, string name, string text) =>
            NoWrap(Text(parent, name, text, 11f, ThemeFont.Body, 800, ThemeToken.InkMutedAlt));

        /// <summary>label 62 · bar · value 38. Returns the fill.</summary>
        private static RectTransform ProgressRow(Transform parent, string name, string label, string value, float ratio,
            ThemeToken color, out TextMeshProUGUI valueText)
        {
            var row = New(name, parent);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 8f, TextAnchor.MiddleLeft);
            var caption = NoWrap(Text(row.transform, "Label", label, 11f, ThemeFont.Body, 400, ThemeToken.Ink));
            Size(caption.gameObject, 62f, -1f);
            var bar = ArtBar(row.transform, "Bar", TinyArt.SmallBarBase, BarScale, out _, out var fill);
            Size(bar, 0f, ArtSize(TinyArt.SmallBarBase, BarScale).y, 1f);
            Rounded(fill.gameObject, color, 0f).raycastTarget = false;
            fill.anchorMax = new Vector2(ratio, 1f);
            valueText = NoWrap(Text(row.transform, "Value", value, 11f, ThemeFont.Body, 400, ThemeToken.Ink,
                TextAlignmentOptions.Right));
            Size(valueText.gameObject, 38f, -1f);
            return fill;
        }

        /// <summary>The shared 26px dots, made smaller so ten fit the 270px column (clones copy the first cell).</summary>
        private static void ShrinkDots(GameObject dots, float size, float gap, float markSize)
        {
            dots.GetComponent<HorizontalLayoutGroup>().spacing = Px(gap);
            dots.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            foreach (Transform cell in dots.transform)
            {
                Size(cell.gameObject, size, size);
                SetRadius(cell.GetComponent<Image>(), size / 2f);
                cell.GetComponentInChildren<TMP_Text>(true).fontSize = Px(markSize);
            }
        }

        private static void LegendItem(Transform parent, string name, string label, ThemeToken color)
        {
            var item = New(name, parent);
            Box<HorizontalLayoutGroup>(item, 0f, 0f, 0f, 0f, 4f, TextAnchor.MiddleLeft);
            var chip = New("Chip", item.transform);
            Rounded(chip, color, 1f).raycastTarget = false;
            Size(chip, 8f, 8f);
            NoWrap(Text(item.transform, "Label", label, 10f, ThemeFont.Body, 400, ThemeToken.InkMuted));
        }

        // ---- UITest_Practice ----

        private static void BuildTestScene(GameObject uiRootPrefab, GameObject hudPrefab, GameObject toastPrefab,
            GameObject bookPrefab, GameObject practicePrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera", typeof(Camera));
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = GroundStandIn; // flat stand-in for the game behind the UI
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var service = new GameObject("CameraFeedService").AddComponent<CameraFeedService>();
            SetEnum(service, "mode", (int)CameraFeedMode.Fake);

            var uiRoot = UIBuilder.Instantiate(uiRootPrefab, null);
            var hud = UIBuilder.Instantiate(hudPrefab, uiRoot.transform.Find("HUDCanvas"));
            var toastCanvas = uiRoot.transform.Find("ToastCanvas");
            UIBuilder.Instantiate(toastPrefab, toastCanvas);
            var popups = uiRoot.transform.Find("PopupCanvas");
            var book = UIBuilder.Instantiate(bookPrefab, popups);
            var practice = UIBuilder.Instantiate(practicePrefab, popups);

            var controller = new GameObject("UITestPractice").AddComponent<UITestPracticeController>();
            Assign(controller, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(controller, "book", book.GetComponent<SignBookScreen>());
            Assign(controller, "practice", practice.GetComponent<PracticeScreen>());
            Assign(controller, "videoFront", AssetDatabase.LoadAssetAtPath<VideoClip>(TestVideoFront));
            Assign(controller, "videoAngle", AssetDatabase.LoadAssetAtPath<VideoClip>(TestVideoAngle));
            // Over the popup layer: practice covers the whole screen.
            Assign(controller, "help", BuildHelp(toastCanvas));

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[UI] Scene written to " + ScenePath);
        }

        private static GameObject BuildHelp(Transform canvas)
        {
            var panel = New("TestHelp", canvas);
            Center(Rect(panel), 580f, 200f);
            ArtFrame(panel, TinyArt.SpecialPaper, PanelScale);
            var pad = ArtPadding(TinyArt.SpecialPaper, PanelScale, 14f, 8f);
            var text = Text(panel.transform, "Text",
                "<b>UITEST PRACTICE</b>  (F1 ẩn/hiện)\n" +
                "P · vào Trạm Luyện Tập (lượt 5/10)     B · mở Sổ, bấm thẻ → luyện 1 ký hiệu\n" +
                "Trong lúc luyện:  1 · ký đúng   2 · ký sai (model thấy S)   3 · không chắc\n" +
                "Bỏ qua · qua lượt     ← Sổ · về Sổ (Trạm: mở Sổ đè lên)\n" +
                "Ký thêm 4 lượt sẽ tới “Kiểm tra nhanh”: video mẫu ẩn     Esc · đóng",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, pad.x, pad.y, pad.z, pad.w);
            panel.SetActive(false);
            return panel;
        }
    }
}
