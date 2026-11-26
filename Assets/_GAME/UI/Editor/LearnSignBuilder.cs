using System.Collections.Generic;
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
    /// Step 4 of UI_LAYOUT_SPEC §5: Popup_LearnSign (NewSign.dc.html) with the shared SignVideoView and AttemptDots
    /// prefabs, and the UITest_LearnSign scene where a fight needs a sign that is not in the book yet
    /// (<see cref="LearnSignGate"/>). Rebuilding overwrites the files: change the layout here.
    /// </summary>
    public static class LearnSignBuilder
    {
        public const string PopupPath = UIAssetSetup.Root + "/Prefabs/Popup_LearnSign.prefab";
        public const string VideoViewPath = UIAssetSetup.Root + "/Prefabs/Shared/SignVideoView.prefab";
        public const string AttemptDotsPath = UIAssetSetup.Root + "/Prefabs/Shared/AttemptDots.prefab";
        private const string ScenePath = UIAssetSetup.Root + "/Scenes/UITest_LearnSign.unity";

        // Mockup px per source px.
        private const float PanelScale = 0.375f;
        private const float ButtonScale = 0.25f;
        private const float RibbonScale = 0.375f;

        private static readonly Color RewardBg = UITheme.Hex("#E3F1F2");
        private static readonly Color GroundStandIn = UITheme.Hex("#5E8A50");

        [MenuItem("Tools/SignQuest/UI/Build Popup_LearnSign + UITest_LearnSign")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var cameraFeed = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.CameraFeedViewPath);
            var uiRoot = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.UIRootPath);
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.HudPath);
            var keyPrompt = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.KeyPromptPath);
            var toast = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.ToastPath);
            var encounter = AssetDatabase.LoadAssetAtPath<GameObject>(EncounterBuilder.PopupPath);
            if (cameraFeed == null || uiRoot == null || hud == null || keyPrompt == null || toast == null ||
                encounter == null)
            {
                Debug.LogError("[UI] Build Foundation, HUD_Explore and Popup_Encounter first");
                return;
            }

            var dots = BuildAttemptDots();
            var video = BuildVideoView();
            var popup = BuildPopup(cameraFeed, dots, video);
            BuildTestScene(uiRoot, hud, keyPrompt, toast, encounter, popup);
        }

        // ---- AttemptDots: round marks, 26 px, gap 6 ----

        public static GameObject BuildAttemptDots()
        {
            var root = New("AttemptDots", null);
            Rect(root).sizeDelta = Px(90f, 26f);
            Box<HorizontalLayoutGroup>(root, 0f, 0f, 0f, 0f, 6f, TextAnchor.MiddleCenter);
            var cells = new List<Image>();
            for (int i = 0; i < 3; i++)
            {
                var cell = New("Dot", root.transform);
                var image = Rounded(cell, ThemeToken.Good, 13f);
                image.raycastTarget = false;
                Size(cell, 26f, 26f);
                var mark = Text(cell.transform, "Mark", i < 2 ? "√" : "", 14f, ThemeFont.Body, 800, ThemeToken.White,
                    TextAlignmentOptions.Center);
                Stretch(mark.rectTransform, 0f, -4f, 0f, -2f);
                if (i == 2)
                {
                    image.sprite = UIAssetSetup.RingSprite;
                    image.type = Image.Type.Simple;
                    image.GetComponent<ThemeColor>().Token = ThemeToken.Gold;
                }
                cells.Add(image);
            }
            var dots = root.AddComponent<AttemptDots>();
            AssignList(dots, "cells", cells.ToArray());
            Assign(dots, "discSprite", UIAssetSetup.RoundRectSprite);
            Assign(dots, "ringSprite", UIAssetSetup.RingSprite);
            return SavePrefab(root, AttemptDotsPath);
        }

        // ---- SignVideoView: video box 260 high with an expand button + a row of two speed buttons (0,5× · 1×) ----

        public static GameObject BuildVideoView()
        {
            var root = New("SignVideoView", null);
            Rect(root).sizeDelta = Px(260f, 310f);
            root.AddComponent<VideoPlayer>();
            Box<VerticalLayoutGroup>(root, 0f, 0f, 0f, 0f, 10f, TextAnchor.UpperLeft, true);

            var box = New("VideoBox", root.transform);
            Size(box, -1f, 260f);
            ArtFrame(box, TinyArt.WoodTable, PanelScale);
            var pad = ArtPadding(TinyArt.WoodTable, PanelScale);
            var inner = New("Screen", box.transform);
            Stretch(Rect(inner), pad.x, pad.y, pad.z, pad.w);
            Rounded(inner, ThemeToken.CamBg, 0f).raycastTarget = false;
            inner.AddComponent<RectMask2D>();
            var screen = New("Video", inner.transform, typeof(RawImage)).GetComponent<RawImage>();
            screen.raycastTarget = false;
            Stretch(screen.rectTransform);
            var fitter = screen.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 4f / 3f;

            var placeholder = New("Placeholder", inner.transform);
            Stretch(Rect(placeholder));
            var placeholderText = Text(placeholder.transform, "Text", "Chưa có video mẫu", 12f, ThemeFont.Body, 400,
                ThemeToken.ParchmentDark, TextAlignmentOptions.Center);
            Stretch(placeholderText.rectTransform, 16f, 16f, 16f, 16f);

            var label = Outlined(NoWrap(Text(box.transform, "Label", "VIDEO MẪU", 10f, ThemeFont.Body, 800,
                ThemeToken.Gold)));
            TopLeft(label.rectTransform, pad.x + 8f, pad.y + 6f, 120f, 14f);

            var expand = IconButton(inner.transform, "Expand", UIAssetSetup.ExpandSprite, 28f);
            BottomRight(Rect(expand.gameObject), 6f, 6f, 28f, 28f);

            var grid = New("Buttons", root.transform);
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.spacing = Px(6f, 6f);
            layout.cellSize = Px((260f - 6f) / 2f, 40f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;

            var view = root.AddComponent<SignVideoView>();
            ToggleButton(grid.transform, "HalfSpeed", "0,5×", view, "halfSpeedButton", "halfSpeedOn");
            ToggleButton(grid.transform, "NormalSpeed", "1×", view, "normalSpeedButton", "normalSpeedOn");
            Assign(view, "screen", screen);
            Assign(view, "placeholder", placeholder);
            Assign(view, "placeholderText", placeholderText);
            Assign(view, "aspect", fitter);
            Assign(view, "expandButton", expand);
            BuildExpandedVideo(root, view);
            return SavePrefab(root, VideoViewPath);
        }

        /// <summary>
        /// The expanded video: a sorting canvas that <see cref="SignVideoView"/> stretches over the whole screen at
        /// runtime, with a dark backdrop (click = shrink), the video fitted inside a 48 px margin and a shrink button.
        /// </summary>
        private static void BuildExpandedVideo(GameObject root, SignVideoView view)
        {
            var expanded = New("Expanded", root.transform, typeof(Canvas), typeof(GraphicRaycaster));
            Ignore(expanded);
            Stretch(Rect(expanded));

            var backdrop = New("Backdrop", expanded.transform);
            Stretch(Rect(backdrop));
            var backdropButton = backdrop.AddComponent<Button>();
            backdropButton.targetGraphic = Rounded(backdrop, ThemeToken.Night, 0f, 0.85f);
            backdropButton.transition = Selectable.Transition.None;

            var frame = New("Frame", expanded.transform);
            Stretch(Rect(frame), 48f, 48f, 48f, 48f);
            var screen = New("Video", frame.transform, typeof(RawImage)).GetComponent<RawImage>();
            Stretch(screen.rectTransform);
            var fitter = screen.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9f;

            var collapse = IconButton(expanded.transform, "Collapse", UIAssetSetup.CollapseSprite, 40f);
            BottomRight(Rect(collapse.gameObject), 16f, 16f, 40f, 40f);

            Assign(view, "expandedRoot", Rect(expanded));
            Assign(view, "expandedScreen", screen);
            Assign(view, "expandedAspect", fitter);
            Assign(view, "collapseButton", collapse);
            Assign(view, "expandedBackdrop", backdropButton);
            expanded.SetActive(false);
        }

        /// <summary>Round dark button with a white icon (video expand / shrink).</summary>
        private static Button IconButton(Transform parent, string name, Sprite icon, float size)
        {
            var go = New(name, parent);
            var button = go.AddComponent<Button>();
            button.targetGraphic = Rounded(go, ThemeToken.Night, size * 0.5f, 0.7f);
            var image = New("Icon", go.transform, typeof(Image)).GetComponent<Image>();
            image.sprite = icon;
            image.raycastTarget = false;
            Stretch(image.rectTransform, size * 0.22f, size * 0.22f, size * 0.22f, size * 0.22f);
            return button;
        }

        /// <summary>Blue button with a gold rim ("On") shown while its option is active.</summary>
        private static void ToggleButton(Transform parent, string name, string label, SignVideoView view,
            string buttonField, string onField)
        {
            var button = ArtButton(parent, name, label, TinyArt.BigButtonBlue, ButtonScale, 40f);
            var on = New("On", button.transform);
            Rounded(on, ThemeToken.Gold, 8f).raycastTarget = false;
            Stretch(Rect(on), -3f, -3f, -3f, -3f);
            Ignore(on);
            on.transform.SetAsFirstSibling();
            on.SetActive(false);
            Assign(view, buttonField, button);
            Assign(view, onField, on);
        }

        // ---- Popup_LearnSign ----

        public static GameObject BuildPopup(GameObject cameraFeedPrefab, GameObject dotsPrefab, GameObject videoPrefab)
        {
            var root = New("Popup_LearnSign", null);
            Stretch(Rect(root));
            var screen = root.AddComponent<LearnSignScreen>();
            SetBool(screen, "hidesHud", true);

            var background = New("Background", root.transform);
            Stretch(Rect(background));
            Rounded(background, ThemeToken.Night, 0f); // raycast target: blocks clicks to the game

            BuildTopBar(root.transform, screen, dotsPrefab);

            var video = UIBuilder.Instantiate(videoPrefab, root.transform);
            ColumnLeft(Rect(video), 24f, 72f, 260f, 24f);
            Assign(screen, "video", video.GetComponent<SignVideoView>());

            BuildCenter(root.transform, screen, cameraFeedPrefab);
            BuildHowTo(root.transform, screen);
            root.SetActive(false);
            return SavePrefab(root, PopupPath);
        }

        // top 18, left/right 24, 40 high: "KÝ HIỆU MỚI" ribbon, why, then "Ký đúng" and the 3 dots on the right.
        private static void BuildTopBar(Transform parent, LearnSignScreen screen, GameObject dotsPrefab)
        {
            var bar = New("TopBar", parent);
            TopStretch(Rect(bar), 24f, 18f, 24f, 40f);
            Box<HorizontalLayoutGroup>(bar, 0f, 0f, 0f, 0f, 12f, TextAnchor.MiddleLeft);

            var badge = SmallRibbon(bar.transform, "Badge", RibbonScale, 6f, TinyArt.SmallRibbonYellow);
            NoWrap(Text(badge.transform, "Text", "KÝ HIỆU MỚI", 12f, ThemeFont.Body, 800, ThemeToken.Ink));
            var context = NoWrap(Text(bar.transform, "Context", "Goblin mang một ký hiệu bạn chưa học. Học xong sẽ quay lại trận.",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment));
            context.overflowMode = TextOverflowModes.Ellipsis;
            Size(context.gameObject, 0f, -1f, 1f);
            NoWrap(Text(bar.transform, "DotsLabel", "Ký đúng", 12f, ThemeFont.Body, 400, ThemeToken.Parchment));
            var dots = UIBuilder.Instantiate(dotsPrefab, bar.transform);

            // Leave the lesson (Esc does the same): "Esc · đóng" and a ✕ like the other popups.
            NoWrap(Text(bar.transform, "CloseHint", "Esc · đóng", 12f, ThemeFont.Body, 400, ThemeToken.Parchment));
            var close = New("Close", bar.transform);
            Size(close, 40f, 40f);
            var closeImage = close.AddComponent<Image>();
            SetArt(closeImage, TinyArt.CloseIcon, 1f);
            closeImage.preserveAspect = true;
            closeImage.raycastTarget = true;
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = closeImage;

            Assign(screen, "closeButton", closeButton);
            Assign(screen, "context", context);
            Assign(screen, "dots", dots.GetComponent<AttemptDots>());
        }

        // left 300, right 316, top 72, bottom 24: the player's camera (fills the height) and the last attempt.
        private static void BuildCenter(Transform parent, LearnSignScreen screen, GameObject cameraFeedPrefab)
        {
            var center = New("Center", parent);
            Stretch(Rect(center), 300f, 72f, 316f, 24f);
            Box<VerticalLayoutGroup>(center, 0f, 0f, 0f, 0f, 10f, TextAnchor.UpperLeft, true);

            var camera = New("Camera", center.transform);
            Size(camera, -1f, 0f, -1f, 1f);
            ArtFrame(camera, TinyArt.WoodTable, PanelScale);
            var pad = ArtPadding(TinyArt.WoodTable, PanelScale);
            var feed = FoundationBuilder.PlaceCameraFeed(cameraFeedPrefab, camera.transform, "CameraFeedView",
                new Vector2(680f, 480f), 3f, ThemeToken.Cyan, 6f);
            Stretch(feed, pad.x, pad.y, pad.z, pad.w);
            var info = Outlined(NoWrap(Text(camera.transform, "Info", "CAM CỦA BẠN · mirror · 30 fps", 11f, ThemeFont.Body,
                800, ThemeToken.Cyan)));
            TopLeft(info.rectTransform, pad.x + 14f, pad.y + 10f, 300f, 16f);

            var last = New("LastAttempt", center.transform);
            ArtFrame(last, TinyArt.Paper, PanelScale);
            Box<HorizontalLayoutGroup>(last, ArtPadding(TinyArt.Paper, PanelScale, 14f, 6f), 14f, TextAnchor.MiddleLeft);
            var scoreColumn = New("Score", last.transform);
            Box<VerticalLayoutGroup>(scoreColumn, 0f, 0f, 0f, 0f, 0f, TextAnchor.MiddleCenter);
            Size(scoreColumn, 86f, -1f);
            NoWrap(Text(scoreColumn.transform, "Caption", "LẦN VỪA RỒI", 10f, ThemeFont.Body, 800, ThemeToken.InkMutedAlt));
            var score = NoWrap(Text(scoreColumn.transform, "Value", "72", 34f, ThemeFont.Pixel, 700, ThemeToken.HintBorder));
            var feedback = Text(last.transform, "Feedback",
                "<b>Gần đúng.</b> Tay đúng hình chữ C nhưng vuốt chưa đủ dài. Kéo từ ngực trên xuống bụng. Ký đúng thêm <b>1 lần</b>.",
                13f, ThemeFont.Body, 400, ThemeToken.Ink);
            Size(feedback.gameObject, 0f, -1f, 1f);

            Assign(screen, "cameraInfo", info);
            Assign(screen, "lastAttempt", last);
            Assign(screen, "lastScore", score);
            Assign(screen, "lastScoreColor", score.GetComponent<ThemeColor>());
            Assign(screen, "feedback", feedback);
        }

        // right 24, top 72, bottom 24, width 276, paper: kind, glyph 46, meaning, handshape / place / movement,
        // "Đừng nhầm với", first-time reward at the bottom.
        private static void BuildHowTo(Transform parent, LearnSignScreen screen)
        {
            var panel = New("HowTo", parent);
            ColumnRight(Rect(panel), 24f, 72f, 276f, 24f);
            ArtFrame(panel, TinyArt.Paper, PanelScale);
            Box<VerticalLayoutGroup>(panel, ArtPadding(TinyArt.Paper, PanelScale, 16f, 10f), 12f, TextAnchor.UpperLeft,
                true);

            var badgeRow = New("KindRow", panel.transform);
            Box<HorizontalLayoutGroup>(badgeRow, 0f, 0f, 0f, 0f, 6f, TextAnchor.MiddleLeft);
            var badge = New("KindBadge", badgeRow.transform);
            Rounded(badge, ThemeToken.InkBorder, 4f);
            Box<HorizontalLayoutGroup>(badge, 8f, 8f, 2f, 2f, 0f, TextAnchor.MiddleCenter);
            var kind = NoWrap(Text(badge.transform, "Text", "TỪ", 11f, ThemeFont.Body, 800, ThemeToken.Parchment));

            var glyph = NoWrap(Text(panel.transform, "Glyph", "HUNGRY", 46f, ThemeFont.Pixel, 700, ThemeToken.Ink));
            var meaning = Text(panel.transform, "Meaning", "“đói”", 15f, ThemeFont.Body, 400, ThemeToken.Ink);

            var details = New("Details", panel.transform);
            Box<VerticalLayoutGroup>(details, 0f, 0f, 0f, 0f, 8f, TextAnchor.UpperLeft, true);
            var handshape = Detail(details.transform, "Handshape", "HÌNH TAY", "Chữ C, lòng tay hướng vào người");
            var location = Detail(details.transform, "Location", "VỊ TRÍ", "Ngực trên");
            var movement = Detail(details.transform, "Movement", "CHUYỂN ĐỘNG", "Vuốt thẳng xuống một lần");

            var confusable = New("Confusable", panel.transform);
            Panel(confusable, ThemeToken.HintBg, 10f, 2f, ThemeToken.HintBorder);
            Box<VerticalLayoutGroup>(confusable, 2f + 12f, 2f + 12f, 2f + 8f, 2f + 8f, 4f, TextAnchor.UpperLeft, true);
            NoWrap(Text(confusable.transform, "Caption", "ĐỪNG NHẦM VỚI", 11f, ThemeFont.Body, 800, ThemeToken.HintBorder));
            var line = New("Line", confusable.transform);
            Box<HorizontalLayoutGroup>(line, 0f, 0f, 0f, 0f, 6f, TextAnchor.UpperLeft);
            var confusableGlyph = NoWrap(Text(line.transform, "Glyph", "STUCK:", 13f, ThemeFont.Pixel, 700, ThemeToken.Ink));
            var confusableNote = Text(line.transform, "Note", "chữ V chạm cổ, không vuốt xuống ngực.", 12f, ThemeFont.Body,
                400, ThemeToken.Ink);
            Size(confusableNote.gameObject, 0f, -1f, 1f);

            Size(New("Spacer", panel.transform), -1f, 0f, -1f, 1f);

            var reward = New("Reward", panel.transform);
            Flat(reward, RewardBg, 8f).raycastTarget = false;
            Box<HorizontalLayoutGroup>(reward, 10f, 10f, 8f, 8f, 0f, TextAnchor.MiddleLeft);
            var rewardText = Text(reward.transform, "Text", "<b>Lần đầu học</b> +5 coin · +15 EXP", 12f, ThemeFont.Body, 400,
                ThemeToken.Ink);
            Size(rewardText.gameObject, 0f, -1f, 1f);

            Assign(screen, "kindBadge", kind);
            Assign(screen, "glyph", glyph);
            Assign(screen, "meaning", meaning);
            Assign(screen, "handshape", handshape);
            Assign(screen, "location", location);
            Assign(screen, "movement", movement);
            Assign(screen, "confusable", confusable);
            Assign(screen, "confusableGlyph", confusableGlyph);
            Assign(screen, "confusableNote", confusableNote);
            Assign(screen, "reward", reward);
            Assign(screen, "rewardText", rewardText);
        }

        private static TextMeshProUGUI Detail(Transform parent, string name, string caption, string value)
        {
            var block = New(name, parent);
            Box<VerticalLayoutGroup>(block, 0f, 0f, 0f, 0f, 0f, TextAnchor.UpperLeft, true);
            NoWrap(Text(block.transform, "Caption", caption, 11f, ThemeFont.Body, 800, ThemeToken.InkMutedAlt));
            return Text(block.transform, "Value", value, 13f, ThemeFont.Body, 400, ThemeToken.Ink);
        }

        // ---- UITest_LearnSign ----

        private const float OrthoSize = 5f;

        private static void BuildTestScene(GameObject uiRootPrefab, GameObject hudPrefab, GameObject keyPromptPrefab,
            GameObject toastPrefab, GameObject encounterPrefab, GameObject learnPrefab)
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

            // Invisible point where the goblin would stand (as in UITest_Encounter).
            var target = new GameObject("EncounterTarget").transform;
            target.position = MockupToWorld(616f, 292f) - new Vector3(0f, 0.9f, 0f);

            var uiRoot = UIBuilder.Instantiate(uiRootPrefab, null);
            var hudCanvas = uiRoot.transform.Find("HUDCanvas");
            var popups = uiRoot.transform.Find("PopupCanvas");
            var hud = UIBuilder.Instantiate(hudPrefab, hudCanvas);
            var prompt = UIBuilder.Instantiate(keyPromptPrefab, hudCanvas);
            UIBuilder.Instantiate(toastPrefab, uiRoot.transform.Find("ToastCanvas"));
            var encounter = UIBuilder.Instantiate(encounterPrefab, popups);
            var learn = UIBuilder.Instantiate(learnPrefab, popups);

            var controller = new GameObject("UITestLearnSign").AddComponent<UITestLearnSignController>();
            Assign(controller, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(controller, "keyPrompt", prompt.GetComponent<KeyPrompt>());
            Assign(controller, "target", target);
            Assign(controller, "encounter", encounter.GetComponent<EncounterScreen>());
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
                "<b>UITEST LEARNSIGN</b>  (F1 ẩn/hiện)\n" +
                "F · đánh goblin: ký hiệu HUNGRY chưa có trong Sổ → học trước\n" +
                "Trong bài học:  1 · ký đúng   2 · gần đúng (72)   3 · ký sai\n" +
                "Ký đúng 3 lần → thêm vào Sổ, toast, vào trận với HUNGRY\n" +
                "Esc · rời bài học (huỷ)     R · quên HUNGRY để học lại",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, pad.x, pad.y, pad.z, pad.w);
            panel.SetActive(false);
            return panel;
        }

        private static void AssignList(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var list = serialized.FindProperty(field);
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
