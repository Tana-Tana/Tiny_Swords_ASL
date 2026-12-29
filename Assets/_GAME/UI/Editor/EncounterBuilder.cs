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
    /// Step 3 of UI_LAYOUT_SPEC §5: Popup_Encounter (Combat.dc.html, monster and chest) with the shared SignCard,
    /// SignScoreMeter and HintPanel prefabs, and the UITest_Encounter scene. The idle state of the mockup is the
    /// HUD plus a KeyPrompt, so the scene reuses those. Rebuilding overwrites the files: change the layout here.
    /// </summary>
    public static class EncounterBuilder
    {
        public const string PopupPath = UIAssetSetup.Root + "/Prefabs/Popup_Encounter.prefab";
        public const string SignCardPath = UIAssetSetup.Root + "/Prefabs/Shared/SignCard.prefab";
        public const string ScoreMeterPath = UIAssetSetup.Root + "/Prefabs/Shared/SignScoreMeter.prefab";
        public const string HintPanelPath = UIAssetSetup.Root + "/Prefabs/Shared/HintPanel.prefab";
        private const string ScenePath = UIAssetSetup.Root + "/Scenes/UITest_Encounter.unity";

        // Mockup px per source px.
        private const float PanelScale = 0.375f;
        private const float HintScale = 0.25f;
        private const float ButtonScale = 0.25f;
        private const float TitleRibbonScale = 0.4375f;
        private const float TagRibbonScale = 0.375f;
        private const float BarScale = 0.375f;
        private const float ScoreBarScale = 0.5f;

        // Score band backgrounds (no sprite fits a 4-cell legend): failed, pass, strong, perfect.
        private static readonly Color[] TierColors =
        {
            UITheme.Hex("#4A2A2A"), UITheme.Hex("#3A3F4F"), UITheme.Hex("#23707A"), UITheme.Hex("#7A5A12"),
        };
        private static readonly Color RecognizingDot = UITheme.Hex("#D9483F");
        private static readonly Color GroundStandIn = UITheme.Hex("#5E8A50");

        [MenuItem("Tools/SignQuest/UI/Build Popup_Encounter + UITest_Encounter")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var cameraFeed = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.CameraFeedViewPath);
            var uiRoot = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.UIRootPath);
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.HudPath);
            var keyPrompt = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.KeyPromptPath);
            var toast = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.ToastPath);
            if (cameraFeed == null || uiRoot == null || hud == null || keyPrompt == null || toast == null)
            {
                Debug.LogError("[UI] Build Foundation and HUD_Explore first");
                return;
            }

            var signCard = BuildSignCard();
            var scoreMeter = BuildScoreMeter();
            var hintPanel = BuildHintPanel();
            var popup = BuildPopup(cameraFeed, signCard, scoreMeter, hintPanel);
            BuildTestScene(uiRoot, hud, keyPrompt, toast, popup);
        }

        // ---- SignCard: badge + reason, big glyph (+ picture), meaning, on paper ----

        public static GameObject BuildSignCard()
        {
            var root = New("SignCard", null);
            Rect(root).sizeDelta = Px(330f, 180f);
            ArtFrame(root, TinyArt.Paper, PanelScale);
            Box<VerticalLayoutGroup>(root, ArtPadding(TinyArt.Paper, PanelScale, 14f, 8f), 8f, TextAnchor.UpperLeft, true);

            var header = New("Header", root.transform);
            Box<HorizontalLayoutGroup>(header, 0f, 0f, 0f, 0f, 8f, TextAnchor.MiddleLeft);
            var badge = New("KindBadge", header.transform);
            Rounded(badge, ThemeToken.InkBorder, 4f);
            Box<HorizontalLayoutGroup>(badge, 8f, 8f, 2f, 2f, 0f, TextAnchor.MiddleCenter);
            var kind = NoWrap(Text(badge.transform, "Text", "CHỮ CÁI", 11f, ThemeFont.Body, 800, ThemeToken.Parchment));
            var reason = NoWrap(Text(header.transform, "Reason", "ÔN ĐIỂM YẾU", 11f, ThemeFont.Body, 800,
                ThemeToken.HintBorder));

            var glyphRow = New("GlyphRow", root.transform);
            Box<HorizontalLayoutGroup>(glyphRow, 0f, 0f, 0f, 0f, 14f, TextAnchor.MiddleLeft);
            var glyph = NoWrap(Text(glyphRow.transform, "Glyph", "T", 84f, ThemeFont.Pixel, 700, ThemeToken.Ink));
            var picture = New("Picture", glyphRow.transform, typeof(Image)).GetComponent<Image>();
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            Size(picture.gameObject, 76f, 76f);
            picture.gameObject.SetActive(false);

            var meaning = Text(root.transform, "Meaning", "Chữ T", 13f, ThemeFont.Body, 400, ThemeToken.Ink);

            var view = root.AddComponent<SignCardView>();
            Assign(view, "kindBadge", kind);
            Assign(view, "reason", reason);
            Assign(view, "glyph", glyph);
            Assign(view, "picture", picture);
            Assign(view, "meaning", meaning);
            SetFloat(view, "letterGlyphSize", Px(84f));
            SetFloat(view, "wordGlyphSize", Px(48f));
            return SavePrefab(root, SignCardPath);
        }

        // ---- SignScoreMeter: big score + label | c / s / v bars, on dark paper ----

        public static GameObject BuildScoreMeter()
        {
            var root = New("SignScoreMeter", null);
            Rect(root).sizeDelta = Px(520f, 100f);
            ArtFrame(root, TinyArt.SpecialPaper, PanelScale);
            Box<HorizontalLayoutGroup>(root, ArtPadding(TinyArt.SpecialPaper, PanelScale, 12f, 4f), 18f,
                TextAnchor.MiddleLeft);

            var left = New("Score", root.transform);
            Box<VerticalLayoutGroup>(left, 0f, 0f, 0f, 0f, 0f, TextAnchor.MiddleCenter);
            Size(left, 86f, -1f);
            NoWrap(Text(left.transform, "Caption", "SIGN SCORE", 11f, ThemeFont.Body, 600, ThemeToken.ParchmentDark));
            var score = Outlined(NoWrap(Text(left.transform, "Value", "84", 44f, ThemeFont.Pixel, 700, ThemeToken.Gold)));
            var label = Outlined(NoWrap(Text(left.transform, "Label", "Đòn mạnh", 12f, ThemeFont.Body, 800,
                ThemeToken.Cyan)));

            var parts = New("Parts", root.transform);
            Box<VerticalLayoutGroup>(parts, 0f, 0f, 0f, 0f, 6f, TextAnchor.MiddleLeft, true);
            Size(parts, -1f, -1f, 1f);
            var view = root.AddComponent<SignScoreMeter>();
            ScorePart(parts.transform, "Confidence", "Độ tin cậy c", 0.88f, view, "confidenceFill", "confidenceValue");
            ScorePart(parts.transform, "Stability", "Độ ổn định s", 0.86f, view, "stabilityFill", "stabilityValue");
            ScorePart(parts.transform, "Speed", "Tốc độ v", 0.70f, view, "speedFill", "speedValue");

            Assign(view, "score", score);
            Assign(view, "label", label);
            return SavePrefab(root, ScoreMeterPath);
        }

        private static void ScorePart(Transform parent, string name, string caption, float ratio, SignScoreMeter view,
            string fillField, string valueField)
        {
            var row = New(name, parent);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 8f, TextAnchor.MiddleLeft);
            var text = NoWrap(Text(row.transform, "Caption", caption, 11f, ThemeFont.Body, 400, ThemeToken.ParchmentDark));
            Size(text.gameObject, 90f, -1f);
            var bar = ArtBar(row.transform, "Bar", TinyArt.SmallBarBase, ScoreBarScale, out _, out var fill);
            Size(bar, -1f, ArtSize(TinyArt.SmallBarBase, ScoreBarScale).y, 1f);
            Rounded(fill.gameObject, ThemeToken.Cyan, 0f).raycastTarget = false;
            fill.anchorMax = new Vector2(ratio, 1f);
            var value = NoWrap(Text(row.transform, "Value", UIFormat.Fraction(ratio), 11f, ThemeFont.Body, 600,
                ThemeToken.Parchment, TextAlignmentOptions.Right));
            Size(value.gameObject, 30f, -1f);
            Assign(view, fillField, fill);
            Assign(view, valueField, value);
        }

        // ---- HintPanel: "Gợi ý mức N: …" on paper, video button from level 2 ----

        public static GameObject BuildHintPanel()
        {
            var root = New("HintPanel", null);
            Rect(root).sizeDelta = Px(330f, 60f);
            ArtFrame(root, TinyArt.Paper, HintScale);
            Box<VerticalLayoutGroup>(root, ArtPadding(TinyArt.Paper, HintScale, 12f, 6f), 6f, TextAnchor.UpperLeft, true);
            var text = Text(root.transform, "Text", "<b>Gợi ý mức 1:</b> Nắm tay, ngón cái kẹp giữa ngón trỏ và ngón giữa.",
                12f, ThemeFont.Body, 400, ThemeToken.Ink);
            var video = ArtButton(root.transform, "VideoButton", "Xem video mẫu · Tab", TinyArt.BigButtonBlue, ButtonScale,
                32f);
            video.gameObject.SetActive(false);

            var panel = root.AddComponent<HintPanel>();
            Assign(panel, "text", text);
            Assign(panel, "videoButton", video);
            return SavePrefab(root, HintPanelPath);
        }

        // ---- Popup_Encounter ----

        public static GameObject BuildPopup(GameObject cameraFeedPrefab, GameObject signCardPrefab,
            GameObject scoreMeterPrefab, GameObject hintPanelPrefab)
        {
            var root = New("Popup_Encounter", null);
            Stretch(Rect(root));
            var screen = root.AddComponent<EncounterScreen>();
            SetBool(screen, "hidesHud", true);

            var dim = New("Dim", root.transform, typeof(Image));
            Stretch(Rect(dim));
            Themed(dim.GetComponent<Image>(), ThemeToken.Overlay); // raycast target: blocks clicks to the HUD

            BuildTitle(root.transform, screen);
            BuildLeftColumn(root.transform, screen);
            BuildCamera(root.transform, screen, cameraFeedPrefab);

            var meter = UIBuilder.Instantiate(scoreMeterPrefab, root.transform);
            TopStretch(Rect(meter), 380f, 512f, 380f, 100f);
            Fit(meter, false, true);
            Assign(screen, "scoreMeter", meter.GetComponent<SignScoreMeter>());

            BuildRightColumn(root.transform, screen, signCardPrefab, hintPanelPrefab);

            Assign(screen, "monsterRibbon", TinyArt.RibbonRed.Sprite);
            Assign(screen, "chestRibbon", TinyArt.RibbonYellow.Sprite);
            Assign(screen, "defaultTargetPicture", TinyArt.ChestClosed.Sprite);
            root.SetActive(false);
            return SavePrefab(root, PopupPath);
        }

        // left 24, top 20: "SIGN STANCE" ribbon + tag; Esc at top right; monster timer under the title.
        private static void BuildTitle(Transform parent, EncounterScreen screen)
        {
            var row = New("Title", parent);
            TopLeft(Rect(row), 24f, 14f, 700f, ArtSize(TinyArt.RibbonRed, TitleRibbonScale).y);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 12f, TextAnchor.MiddleLeft);

            var ribbon = New("Ribbon", row.transform);
            var ribbonArt = ArtFrame(ribbon, TinyArt.RibbonRed, TitleRibbonScale);
            Box<HorizontalLayoutGroup>(ribbon, ArtPadding(TinyArt.RibbonRed, TitleRibbonScale, 6f), 0f,
                TextAnchor.MiddleCenter);
            Size(ribbon, -1f, ArtSize(TinyArt.RibbonRed, TitleRibbonScale).y);
            var title = Outlined(NoWrap(Text(ribbon.transform, "Text", "SIGN STANCE", 26f, ThemeFont.Pixel, 700,
                ThemeToken.Gold)));

            var tagRibbon = SmallRibbon(row.transform, "Tag", TagRibbonScale);
            var tag = Outlined(NoWrap(Text(tagRibbon.transform, "Text", "Ký để ra đòn", 12f, ThemeFont.Body, 600,
                ThemeToken.White)));

            var leave = ArtButton(parent, "LeaveButton", "Esc · thoát", TinyArt.BigButtonRed, ButtonScale, 36f);
            TopRight((RectTransform)leave.transform, 24f, 20f, 120f, 36f);
            Fit(leave.gameObject, true, false);

            var timer = New("AttackTimer", parent);
            TopLeft(Rect(timer), 24f, 62f, 520f, 40f);
            Box<VerticalLayoutGroup>(timer, 0f, 0f, 0f, 0f, 2f, TextAnchor.UpperLeft, true);
            ArtBar(timer.transform, "Bar", TinyArt.BarBase, BarScale, out _, out var timerFill);
            Rounded(timerFill.gameObject, ThemeToken.Gold, 0f).raycastTarget = false;
            timerFill.anchorMax = new Vector2(0.64f, 1f);
            var timerText = NoWrap(Text(timer.transform, "Text", "Thời gian ×0,25 · quái ra đòn sau 3,2 s", 11f,
                ThemeFont.Body, 400, ThemeToken.ParchmentDark));

            Assign(screen, "titleRibbon", ribbonArt);
            Assign(screen, "title", title);
            Assign(screen, "modeTag", tag);
            Assign(screen, "leaveButton", leave);
            Assign(screen, "attackTimer", timer);
            Assign(screen, "attackFill", timerFill);
            Assign(screen, "attackText", timerText);
        }

        // left 24, top 108, width 330, gap 12: target card, score bands, player HP.
        private static void BuildLeftColumn(Transform parent, EncounterScreen screen)
        {
            var column = New("LeftColumn", parent);
            TopLeft(Rect(column), 24f, 108f, 330f, 400f);
            Box<VerticalLayoutGroup>(column, 0f, 0f, 0f, 0f, 12f, TextAnchor.UpperLeft, true);
            Fit(column, false, true);

            var card = New("TargetCard", column.transform);
            ArtFrame(card, TinyArt.SpecialPaper, PanelScale);
            Box<VerticalLayoutGroup>(card, ArtPadding(TinyArt.SpecialPaper, PanelScale, 12f, 6f), 6f, TextAnchor.UpperLeft,
                true);
            NoWrap(Text(card.transform, "Caption", "MỤC TIÊU", 11f, ThemeFont.Body, 600, ThemeToken.ParchmentDark));
            var nameRow = New("NameRow", card.transform);
            Box<HorizontalLayoutGroup>(nameRow, 0f, 0f, 0f, 0f, 8f, TextAnchor.LowerLeft);
            var targetName = NoWrap(Text(nameRow.transform, "Name", "Goblin Torch", 16f, ThemeFont.Body, 800,
                ThemeToken.Parchment));
            Size(targetName.gameObject, -1f, -1f, 1f);
            var targetSub = NoWrap(Text(nameRow.transform, "Sub", "Lv 3", 12f, ThemeFont.Body, 400, ThemeToken.Parchment,
                TextAlignmentOptions.BottomRight));

            var hpBar = ArtBar(card.transform, "TargetHp", TinyArt.BarBase, BarScale, out _, out var hpFill);
            RedBarFill(hpFill, BarScale);
            hpFill.anchorMax = new Vector2(0.55f, 1f);

            var pictureFrame = New("TargetPicture", card.transform);
            Size(pictureFrame, -1f, 96f);
            ArtFrame(pictureFrame, TinyArt.Paper, HintScale);
            var picture = New("Picture", pictureFrame.transform, typeof(Image)).GetComponent<Image>();
            picture.sprite = TinyArt.ChestClosed.Sprite;
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            Stretch(picture.rectTransform, 8f, 6f, 8f, 8f);
            pictureFrame.SetActive(false);

            var reward = NoWrap(Text(card.transform, "Reward", "Thưởng 5 coin · 20 EXP", 12f, ThemeFont.Body, 400,
                ThemeToken.ParchmentDark));

            // 2×2 score bands, the current one framed in gold.
            var grid = New("Tiers", column.transform);
            ArtFrame(grid, TinyArt.SpecialPaper, PanelScale);
            var pad = ArtPadding(TinyArt.SpecialPaper, PanelScale, 10f, 4f);
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.padding = new RectOffset(Mathf.RoundToInt(Px(pad.x)), Mathf.RoundToInt(Px(pad.z)),
                Mathf.RoundToInt(Px(pad.y)), Mathf.RoundToInt(Px(pad.w)));
            layout.spacing = Px(6f, 6f);
            layout.cellSize = Px((330f - pad.x - pad.z - 6f) / 2f, 26f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;
            var labels = new TMP_Text[SignScoreTiers.Count];
            var highlights = new GameObject[SignScoreTiers.Count];
            for (int i = 0; i < SignScoreTiers.Count; i++)
            {
                var cell = New("Tier" + i, grid.transform);
                var highlight = New("Highlight", cell.transform);
                Rounded(highlight, ThemeToken.Gold, 8f).raycastTarget = false;
                Stretch(Rect(highlight), -3f, -3f, -3f, -3f);
                highlight.SetActive(i == 2);
                var bg = New("Bg", cell.transform);
                Flat(bg, TierColors[i], 6f).raycastTarget = false;
                Stretch(Rect(bg));
                labels[i] = NoWrap(Text(cell.transform, "Label", EncounterFormat.TierLabel(EncounterKind.Monster, i), 11f,
                    ThemeFont.Body, 600, ThemeToken.Parchment, TextAlignmentOptions.MidlineLeft));
                Stretch(labels[i].rectTransform, 8f, 0f, 4f, 0f);
                highlights[i] = highlight;
            }

            var playerHp = ArtBar(column.transform, "PlayerHp", TinyArt.BarBase, BarScale, out var playerSlot,
                out var playerFill);
            RedBarFill(playerFill, BarScale);
            playerFill.anchorMax = new Vector2(0.62f, 1f);
            var playerText = Outlined(NoWrap(Text(playerSlot, "Text", "HP Pim 62 / 100", 10f, ThemeFont.Body, 800,
                ThemeToken.White, TextAlignmentOptions.MidlineLeft)));
            Stretch(playerText.rectTransform, 6f, -4f, 0f, -4f);

            Assign(screen, "targetName", targetName);
            Assign(screen, "targetSub", targetSub);
            Assign(screen, "targetHpBar", hpBar);
            Assign(screen, "targetHpFill", hpFill);
            Assign(screen, "targetPictureFrame", pictureFrame);
            Assign(screen, "targetPicture", picture);
            Assign(screen, "reward", reward);
            AssignArray(screen, "tierLabels", labels);
            AssignArray(screen, "tierHighlights", highlights);
            Assign(screen, "playerHpFill", playerFill);
            Assign(screen, "playerHpText", playerText);
        }

        // (380, 108), 520×390 on the mockup: large camera in a wooden frame, gold edge = recognizing. It stretches
        // between the two side columns so they never overlap on narrower screens.
        private static void BuildCamera(Transform parent, EncounterScreen screen, GameObject cameraFeedPrefab)
        {
            var frame = New("Camera", parent);
            TopStretch(Rect(frame), 380f, 108f, 380f, 390f);
            ArtFrame(frame, TinyArt.WoodTable, PanelScale);
            var pad = ArtPadding(TinyArt.WoodTable, PanelScale);
            var feed = FoundationBuilder.PlaceCameraFeed(cameraFeedPrefab, frame.transform, "CameraFeedView",
                new Vector2(520f - pad.x - pad.z, 390f - pad.y - pad.w), 3f, ThemeToken.Gold, 6f);
            Stretch(feed, pad.x, pad.y, pad.z, pad.w);

            var status = New("Status", frame.transform);
            TopLeft(Rect(status), pad.x + 12f, pad.y + 10f, 240f, 16f);
            Box<HorizontalLayoutGroup>(status, 0f, 0f, 0f, 0f, 8f, TextAnchor.MiddleLeft);
            var dot = New("Dot", status.transform);
            Flat(dot, RecognizingDot, 5f).raycastTarget = false;
            Size(dot, 10f, 10f);
            var statusText = Outlined(NoWrap(Text(status.transform, "Text", "ĐANG NHẬN DIỆN", 11f, ThemeFont.Body, 800,
                ThemeToken.Parchment)));

            var info = Outlined(NoWrap(Text(frame.transform, "Info", "mirror · 30 fps", 11f, ThemeFont.Body, 600,
                ThemeToken.Cyan, TextAlignmentOptions.TopRight)));
            TopRight(info.rectTransform, pad.z + 12f, pad.y + 10f, 200f, 16f);

            var chip = New("Recognized", frame.transform);
            BottomLeft(Rect(chip), pad.x + 12f, pad.w + 12f, 160f, 36f);
            ArtFrame(chip, TinyArt.Paper, HintScale);
            Box<HorizontalLayoutGroup>(chip, ArtPadding(TinyArt.Paper, HintScale, 12f, 4f), 10f, TextAnchor.MiddleLeft);
            Fit(chip, true, true);
            NoWrap(Text(chip.transform, "Caption", "Nhận được", 11f, ThemeFont.Body, 600, ThemeToken.Ink));
            var recognized = NoWrap(Text(chip.transform, "Glyph", "T", 20f, ThemeFont.Pixel, 700, ThemeToken.Ink));

            var hold = Outlined(NoWrap(Text(frame.transform, "HoldHint", "Giữ tay yên 0,4 s để chốt", 11f, ThemeFont.Body,
                400, ThemeToken.Parchment, TextAlignmentOptions.BottomRight)));
            BottomRight(hold.rectTransform, pad.z + 12f, pad.w + 16f, 240f, 16f);

            Assign(screen, "recognizingDot", dot.GetComponent<Image>());
            Assign(screen, "recognizingText", statusText);
            Assign(screen, "cameraInfo", info);
            Assign(screen, "recognized", recognized);
        }

        // right 24, top 108, width 330, gap 12: caption, SignCard, HintPanel, "Hay nhầm", two buttons.
        private static void BuildRightColumn(Transform parent, EncounterScreen screen, GameObject signCardPrefab,
            GameObject hintPanelPrefab)
        {
            var column = New("RightColumn", parent);
            TopRight(Rect(column), 24f, 108f, 330f, 400f);
            Box<VerticalLayoutGroup>(column, 0f, 0f, 0f, 0f, 12f, TextAnchor.UpperLeft, true);
            Fit(column, false, true);

            Outlined(NoWrap(Text(column.transform, "Caption", "KÝ HIỆU CẦN KÝ", 11f, ThemeFont.Body, 600,
                ThemeToken.Parchment)));
            var card = UIBuilder.Instantiate(signCardPrefab, column.transform);
            var hint = UIBuilder.Instantiate(hintPanelPrefab, column.transform);

            var confusion = New("Confusion", column.transform);
            ArtFrame(confusion, TinyArt.BigButtonBlue, ButtonScale);
            Box<VerticalLayoutGroup>(confusion, ArtPadding(TinyArt.BigButtonBlue, ButtonScale, 8f, 4f), 0f,
                TextAnchor.UpperLeft, true);
            var confusionText = Outlined(Text(confusion.transform, "Text",
                "<b>Hay nhầm:</b> S (2 lần). Với S, ngón cái vắt ngang trước các ngón.", 12f, ThemeFont.Body, 400,
                ThemeToken.White));

            var buttons = New("Buttons", column.transform);
            Box<HorizontalLayoutGroup>(buttons, 0f, 0f, 0f, 0f, 8f, TextAnchor.MiddleLeft);
            var video = ArtButton(buttons.transform, "VideoButton", "Tab · video mẫu", TinyArt.BigButtonBlue, ButtonScale,
                44f);
            Size(video.gameObject, 0f, 44f, 1f);
            var report = ArtButton(buttons.transform, "ReportButton", "Model nhận sai?", TinyArt.BigButtonBlue,
                ButtonScale, 44f);
            Size(report.gameObject, 0f, 44f, 1f);

            Assign(screen, "signCard", card.GetComponent<SignCardView>());
            Assign(screen, "hintPanel", hint.GetComponent<HintPanel>());
            Assign(screen, "confusionBox", confusion);
            Assign(screen, "confusionText", confusionText);
            Assign(screen, "videoButton", video);
            Assign(screen, "reportButton", report);
        }

        // ---- UITest_Encounter ----

        private const float OrthoSize = 5f;

        private static void BuildTestScene(GameObject uiRootPrefab, GameObject hudPrefab, GameObject keyPromptPrefab,
            GameObject toastPrefab, GameObject popupPrefab)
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

            // Invisible point where the goblin / chest would stand (mockup: goblin at 590, 300; bubble above it).
            var target = new GameObject("EncounterTarget").transform;
            target.position = MockupToWorld(616f, 292f) - new Vector3(0f, 0.9f, 0f);

            var uiRoot = UIBuilder.Instantiate(uiRootPrefab, null);
            var hudCanvas = uiRoot.transform.Find("HUDCanvas");
            var hud = UIBuilder.Instantiate(hudPrefab, hudCanvas);
            var prompt = UIBuilder.Instantiate(keyPromptPrefab, hudCanvas);
            UIBuilder.Instantiate(toastPrefab, uiRoot.transform.Find("ToastCanvas"));
            var popup = UIBuilder.Instantiate(popupPrefab, uiRoot.transform.Find("PopupCanvas"));

            var controller = new GameObject("UITestEncounter").AddComponent<UITestEncounterController>();
            Assign(controller, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(controller, "keyPrompt", prompt.GetComponent<KeyPrompt>());
            Assign(controller, "target", target);
            Assign(controller, "popup", popup.GetComponent<EncounterScreen>());
            Assign(controller, "apple", TinyArt.Apple.Sprite);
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

        // Key list for the test scene, F1 shows it.
        private static GameObject BuildHelp(Transform hudCanvas)
        {
            var panel = New("TestHelp", hudCanvas);
            Center(Rect(panel), 520f, 190f);
            ArtFrame(panel, TinyArt.SpecialPaper, PanelScale);
            var pad = ArtPadding(TinyArt.SpecialPaper, PanelScale, 14f, 8f);
            var text = Text(panel.transform, "Text",
                "<b>UITEST ENCOUNTER</b>  (F1 ẩn/hiện)\n" +
                "F · vào trận / mở rương     V · đổi quái ↔ rương     Esc · thoát\n" +
                "Trong popup:  1 · điểm khác (–, 45, 68, 84, 95)\n" +
                "2 · mức gợi ý 0–3     3 · có tay / chưa có tay\n" +
                "Quái: thanh thời gian chạy theo giờ thật, game ×0,25",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, pad.x, pad.y, pad.z, pad.w);
            panel.SetActive(false);
            return panel;
        }

        private static void AssignArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var list = serialized.FindProperty(field);
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
