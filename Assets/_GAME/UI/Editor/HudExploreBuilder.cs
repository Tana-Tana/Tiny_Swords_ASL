using System.Collections.Generic;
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
    /// Step 2 of UI_LAYOUT_SPEC §5: HUD_Explore (Main.dc.html), KeyPrompt and Toast prefabs and the
    /// UITest_HUD_Explore scene. Rebuilding overwrites these files, so change the layout here, not in the prefabs.
    /// The mockup gives the organization (what sits where, sizes); the look comes from Tiny Swords art
    /// (<see cref="TinyArt"/>), not the mockup colors. The game-world stand-ins of the mockup (trees, houses,
    /// Pim, goblin, fake minimap) are not built.
    /// </summary>
    public static class HudExploreBuilder
    {
        public const string HudPath = UIAssetSetup.Root + "/Prefabs/HUD_Explore.prefab";
        public const string KeyPromptPath = UIAssetSetup.Root + "/Prefabs/Shared/KeyPrompt.prefab";
        public const string ToastPath = UIAssetSetup.Root + "/Prefabs/Shared/Toast.prefab";
        private const string ScenePath = UIAssetSetup.Root + "/Scenes/UITest_HUD_Explore.unity";

        // Colors with no sprite to take them from.
        private static readonly Color ExpFill = UITheme.Hex("#3BA3B0");
        private static readonly Color MinimapBg = UITheme.Hex("#2A3A2A");
        private static readonly Color CamLive = UITheme.Hex("#5BD16A");
        private static readonly Color GroundStandIn = UITheme.Hex("#74A85C");

        // Mockup px per source px of each art piece. Small panels use small scales so the 64 px sprite borders fit.
        private const float ChipScale = 0.1875f;
        private const float PromptScale = 0.25f;
        private const float RibbonScale = 0.375f;
        private const float BannerScale = 0.375f;
        private const float MinimapScale = 0.25f;
        private const float CameraFrameScale = 0.375f;
        private const float HpScale = 0.5f;
        private const float ExpScale = 0.375f;

        [MenuItem("Tools/SignQuest/UI/Build HUD_Explore + UITest_HUD_Explore")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var cameraFeed = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.CameraFeedViewPath);
            if (cameraFeed == null) cameraFeed = FoundationBuilder.BuildCameraFeedView();
            var uiRoot = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.UIRootPath);
            if (uiRoot == null) uiRoot = FoundationBuilder.BuildUIRoot();
            var demoPopup = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.DemoPopupPath);
            if (demoPopup == null)
            {
                Debug.LogError("[UI] Popup_Demo prefab missing: run Build Foundation first");
                return;
            }

            var keyPrompt = BuildKeyPrompt();
            var toast = BuildToast();
            var hud = BuildHud(cameraFeed);
            BuildTestScene(uiRoot, hud, keyPrompt, toast, demoPopup);
        }

        // ---- KeyPrompt: "E · Nói chuyện với Bà Vú" on a paper note ----

        public static GameObject BuildKeyPrompt()
        {
            var root = New("KeyPrompt", null);
            var rt = Rect(root);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            ArtFrame(root, TinyArt.Paper, PromptScale);
            Box<HorizontalLayoutGroup>(root, ArtPadding(TinyArt.Paper, PromptScale, 10f, 5f), 8f, TextAnchor.MiddleLeft);
            Fit(root, true, true);

            var key = KeyCap(root.transform, "Key", "E", 26f, 13f);
            var action = NoWrap(Text(root.transform, "Action", "Nói chuyện với Bà Vú", 13f, ThemeFont.Body, 600,
                ThemeToken.Ink));

            root.AddComponent<CanvasGroup>();
            var prompt = root.AddComponent<KeyPrompt>();
            Assign(prompt, "keyLabel", key);
            Assign(prompt, "actionLabel", action);
            root.SetActive(false);
            return SavePrefab(root, KeyPromptPath);
        }

        // ---- Toast: "Đã thêm vào Sổ HUNGRY “đói”" on a blue ribbon ----

        public static GameObject BuildToast()
        {
            // Big enough to read at a glance during play (quest done, +coin, new sign): 1.4× the HUD ribbons.
            const float scale = RibbonScale * 1.4f;
            var root = New("Toast", null);
            float height = ArtSize(TinyArt.RibbonBlue, scale).y;
            TopCenter(Rect(root), 28f, 420f, height);
            ArtFrame(root, TinyArt.RibbonBlue, scale);
            Box<HorizontalLayoutGroup>(root, ArtPadding(TinyArt.RibbonBlue, scale, 10f), 12f, TextAnchor.MiddleCenter);
            Fit(root, true, false);

            var text = Outlined(NoWrap(Text(root.transform, "Text", "Đã thêm vào Sổ", 18f, ThemeFont.Body, 600,
                ThemeToken.White)));
            var glyph = Outlined(NoWrap(Text(root.transform, "Glyph", "HUNGRY", 26f, ThemeFont.Pixel, 700,
                ThemeToken.Gold)));
            var meaning = Outlined(NoWrap(Text(root.transform, "Meaning", "“đói”", 18f, ThemeFont.Body, 400,
                ThemeToken.White)));

            root.AddComponent<CanvasGroup>();
            var toast = root.AddComponent<Toast>();
            Assign(toast, "text", text);
            Assign(toast, "glyph", glyph);
            Assign(toast, "meaning", meaning);
            return SavePrefab(root, ToastPath);
        }

        // ---- HUD_Explore ----

        public static GameObject BuildHud(GameObject cameraFeedPrefab)
        {
            var root = New("HUD_Explore", null);
            Stretch(Rect(root));
            root.AddComponent<CanvasGroup>();
            var screen = root.AddComponent<HudExploreScreen>();
            SetBool(screen, "usesStack", false);
            SetBool(screen, "blocksGameplayInput", false);
            SetBool(screen, "closeOnEscape", false);

            BuildPlayerCard(root.transform, screen);
            BuildRightColumn(root.transform, screen);
            BuildMenu(root.transform, screen);
            BuildCameraPanel(root.transform, screen, cameraFeedPrefab);

            // Corner blocks an overlay can fade out (HudCorners): everything but the player card.
            var serialized = new SerializedObject(screen);
            var corners = serialized.FindProperty("corners");
            string[] names = { "RightColumn", "Menu", "CameraPanel" };
            corners.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
                corners.GetArrayElementAtIndex(i).objectReferenceValue =
                    root.transform.Find(names[i]).gameObject.AddComponent<CanvasGroup>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(root, HudPath);
        }

        // left 20, top 20: avatar 76×76 with a Lv ribbon, then (gap 12) HP bar, EXP bar and the EXP / coin chips.
        private static void BuildPlayerCard(Transform parent, HudExploreScreen screen)
        {
            var card = New("PlayerCard", parent);
            TopLeft(Rect(card), 20f, 20f, 76f + 12f + 240f, 90f);

            var avatar = New("Avatar", card.transform);
            TopLeft(Rect(avatar), 0f, 0f, 76f, 76f);
            ArtFrame(avatar, TinyArt.TinyButtonBlue, 76f / 60f);
            // The drawn part of the portrait fills the button's 60 px inner square.
            var portraitBox = New("Portrait", avatar.transform);
            float portraitScale = 60f / ArtSize(TinyArt.Avatar, 1f).x;
            var portraitSize = ArtSize(TinyArt.Avatar, portraitScale);
            Center(Rect(portraitBox), portraitSize.x, portraitSize.y, 0f, -2f);
            var portrait = ArtFrame(portraitBox, TinyArt.Avatar, portraitScale);

            var levelRibbon = SmallRibbon(avatar.transform, "Level", RibbonScale);
            var levelRect = Rect(levelRibbon);
            levelRect.anchorMin = levelRect.anchorMax = new Vector2(0.5f, 0f);
            levelRect.pivot = new Vector2(0.5f, 0.5f);
            levelRect.anchoredPosition = Px(0f, -2f);
            var level = Outlined(NoWrap(Text(levelRibbon.transform, "Text", "Lv 3", 11f, ThemeFont.Body, 800,
                ThemeToken.White)));

            const float column = 76f + 12f;
            float hpHeight = ArtSize(TinyArt.BarBase, HpScale).y;
            var hpSlot = Bar(card.transform, "HpBar", column, 0f, HpScale, out var hpFill);
            RedBarFill(hpFill, HpScale);
            var hpText = Outlined(NoWrap(Text(hpSlot, "Text", "HP 78 / 100", 11f, ThemeFont.Body, 800, ThemeToken.White,
                TextAlignmentOptions.MidlineLeft)));
            Stretch(hpText.rectTransform, 6f, -4f, 0f, -4f);

            float expTop = hpHeight + 2f;
            Bar(card.transform, "ExpBar", column, expTop, ExpScale, out var expFill);
            Flat(expFill.gameObject, ExpFill, 0f).raycastTarget = false;

            var chips = New("Chips", card.transform);
            TopLeft(Rect(chips), column, expTop + ArtSize(TinyArt.BarBase, ExpScale).y + 4f, 240f, 22f);
            Box<HorizontalLayoutGroup>(chips, 0f, 0f, 0f, 0f, 6f, TextAnchor.UpperLeft);
            var expChip = Chip(chips.transform, "ExpChip");
            var expText = NoWrap(Text(expChip, "Text", "EXP 120 / 200", 12f, ThemeFont.Body, 600, ThemeToken.Ink));
            var coinChip = Chip(chips.transform, "CoinChip");
            var coin = New("Coin", coinChip, typeof(Image)).GetComponent<Image>();
            SetArt(coin, TinyArt.CoinIcon, 1f);
            coin.preserveAspect = true;
            Size(coin.gameObject, 16f, 16f);
            var coinText = NoWrap(Text(coinChip, "Text", "145", 12f, ThemeFont.Body, 600, ThemeToken.Ink));

            Assign(screen, "portrait", portrait);
            Assign(screen, "level", level);
            Assign(screen, "hpFill", hpFill);
            Assign(screen, "hpText", hpText);
            Assign(screen, "expFill", expFill);
            Assign(screen, "expText", expText);
            Assign(screen, "coinText", coinText);
        }

        /// <summary>Wooden bar 240 wide at <paramref name="scale"/>, placed in the card; returns its inner slot.</summary>
        private static RectTransform Bar(Transform parent, string name, float left, float top, float scale,
            out RectTransform fill)
        {
            var bar = ArtBar(parent, name, TinyArt.BarBase, scale, out var slot, out fill);
            TopLeft(Rect(bar), left, top, 240f, ArtSize(TinyArt.BarBase, scale).y);
            return slot;
        }

        /// <summary>Paper chip sized to its content.</summary>
        private static Transform Chip(Transform parent, string name)
        {
            var chip = New(name, parent);
            ArtFrame(chip, TinyArt.Paper, ChipScale);
            Box<HorizontalLayoutGroup>(chip, ArtPadding(TinyArt.Paper, ChipScale, 6f, 1f), 4f, TextAnchor.MiddleCenter);
            return chip.transform;
        }

        // right 20, top 20, width 290: quest scroll, then the minimap (frame + area ribbon). Stacked so a longer
        // quest pushes the minimap down instead of covering it.
        private static void BuildRightColumn(Transform parent, HudExploreScreen screen)
        {
            var column = New("RightColumn", parent);
            TopRight(Rect(column), 20f, 20f, 290f, 300f);
            Box<VerticalLayoutGroup>(column, 0f, 0f, 0f, 0f, 8f, TextAnchor.UpperRight);
            Fit(column, false, true);
            BuildQuestTracker(column.transform, screen);
            BuildMinimap(column.transform, screen);
        }

        private static void BuildQuestTracker(Transform parent, HudExploreScreen screen)
        {
            var panel = New("QuestTracker", parent);
            ArtFrame(panel, TinyArt.Banner, BannerScale);
            Box<VerticalLayoutGroup>(panel, ArtPadding(TinyArt.Banner, BannerScale, 2f, 2f), 6f, TextAnchor.UpperLeft, true);
            Size(panel, 290f, -1f);

            var header = New("Header", panel.transform);
            Box<HorizontalLayoutGroup>(header, 0f, 0f, 0f, 0f, 0f, TextAnchor.UpperLeft);
            var category = NoWrap(Text(header.transform, "Category", "QUEST CHÍNH · CHƯƠNG 1", 11f, ThemeFont.Body, 800,
                ThemeToken.InkMutedAlt));
            Size(category.gameObject, -1f, -1f, 1f);
            var id = NoWrap(Text(header.transform, "Id", "M07", 11f, ThemeFont.Body, 800, ThemeToken.InkMutedAlt,
                TextAlignmentOptions.TopRight));

            var title = Text(panel.transform, "Title", "Goblin ở bìa làng", 16f, ThemeFont.Body, 800, ThemeToken.Ink);

            var steps = New("Steps", panel.transform);
            Box<VerticalLayoutGroup>(steps, 0f, 0f, 0f, 0f, 3f, TextAnchor.UpperLeft, true);
            var rows = new List<QuestStepView>
            {
                StepRow(steps.transform, "√", "Tìm Bà Vú ở trại (35, 27)", ThemeToken.Good),
                StepRow(steps.transform, "○", "Hạ goblin  0 / 2", ThemeToken.Ink),
                StepRow(steps.transform, "○", "Gọi Bà Vú là “mẹ”", ThemeToken.InkMuted),
            };

            Assign(screen, "questPanel", panel);
            Assign(screen, "questCategory", category);
            Assign(screen, "questId", id);
            Assign(screen, "questTitle", title);
            var serialized = new SerializedObject(screen);
            var list = serialized.FindProperty("questSteps");
            list.arraySize = rows.Count;
            for (int i = 0; i < rows.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static QuestStepView StepRow(Transform parent, string markText, string label, ThemeToken color)
        {
            var row = New("Step", parent);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 6f, TextAnchor.UpperLeft);
            var mark = NoWrap(Text(row.transform, "Mark", markText, 12f, ThemeFont.Body, 400, color));
            var text = Text(row.transform, "Text", label, 12f, ThemeFont.Body, 400, color);
            Size(text.gameObject, -1f, -1f, 1f);
            var view = row.AddComponent<QuestStepView>();
            Assign(view, "mark", mark);
            Assign(view, "text", text);
            Assign(view, "markColor", mark.GetComponent<ThemeColor>());
            Assign(view, "textColor", text.GetComponent<ThemeColor>());
            return view;
        }

        // 160×160 wooden frame for the game's real minimap, area-name ribbon over its bottom edge (N hides the frame).
        private static void BuildMinimap(Transform parent, HudExploreScreen screen)
        {
            var block = New("Minimap", parent);
            Box<VerticalLayoutGroup>(block, 0f, 0f, 0f, 0f, -10f, TextAnchor.UpperCenter);

            var frame = New("Frame", block.transform);
            Size(frame, 160f, 160f);
            ArtFrame(frame, TinyArt.WoodTable, MinimapScale);
            var pad = ArtPadding(TinyArt.WoodTable, MinimapScale);
            var map = New("Map", frame.transform);
            Stretch(Rect(map), pad.x, pad.y, pad.z, pad.w);
            Flat(map, MinimapBg, 0f).raycastTarget = false;
            map.AddComponent<RectMask2D>();
            var image = New("MinimapImage", map.transform, typeof(RawImage)).GetComponent<RawImage>();
            image.raycastTarget = false;
            Stretch(image.rectTransform);
            image.enabled = false;

            var ribbon = SmallRibbon(block.transform, "AreaRibbon", RibbonScale);
            var area = Outlined(NoWrap(Text(ribbon.transform, "AreaName", "Làng Khởi Đầu", 11f, ThemeFont.Body, 600,
                ThemeToken.White)));
            KeyCap(ribbon.transform, "Key", "N", 16f, 9f);

            Assign(screen, "minimapFrame", frame);
            Assign(screen, "minimapImage", image);
            Assign(screen, "areaName", area);
        }

        // left 20, bottom 20: three 64×64 tiny blue buttons, gap 8; icon + label.
        private static void BuildMenu(Transform parent, HudExploreScreen screen)
        {
            var row = New("Menu", parent);
            BottomLeft(Rect(row), 20f, 20f, 64f * 3f + 8f * 2f, 64f);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 8f, TextAnchor.LowerLeft);
            Assign(screen, "signBookButton", MenuButton(row.transform, "SignBookButton", "Sổ · B", TinyArt.BookIcon));
            Assign(screen, "mapButton", MenuButton(row.transform, "MapButton", "Map · M", null));
            Assign(screen, "questButton", MenuButton(row.transform, "QuestButton", "Quest · J", TinyArt.ScrollIcon));
        }

        private static Button MenuButton(Transform parent, string name, string label, TinyArt icon)
        {
            var go = New(name, parent);
            Size(go, 64f, 64f);
            const float scale = 64f / 60f;
            var art = ArtFrame(go, TinyArt.TinyButtonBlue, scale);
            art.raycastTarget = true;
            Box<VerticalLayoutGroup>(go, ArtPadding(TinyArt.TinyButtonBlue, scale, -2f, -1f), 0f, TextAnchor.MiddleCenter);
            if (icon != null)
            {
                var image = New("Icon", go.transform, typeof(Image)).GetComponent<Image>();
                SetArt(image, icon, 1f);
                image.preserveAspect = true;
                Size(image.gameObject, 28f, 28f);
            }
            else
            {
                // No map icon in the project yet.
                var placeholder = New("PH_IconMap", go.transform);
                Rounded(placeholder, ThemeToken.Parchment, 4f, 0.8f).raycastTarget = false;
                Size(placeholder, 22f, 22f);
            }
            Outlined(NoWrap(Text(go.transform, "Label", label, 10f, ThemeFont.Body, 800, ThemeToken.White)));

            var button = go.AddComponent<Button>();
            button.targetGraphic = art;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            return button;
        }

        // right 20, bottom 20, width 288, wooden frame: feed 200 high, "Vừa ký HELLO [92]", shortcut line.
        private static void BuildCameraPanel(Transform parent, HudExploreScreen screen, GameObject cameraFeedPrefab)
        {
            var panel = New("CameraPanel", parent);
            BottomRight(Rect(panel), 20f, 20f, 288f, 280f);
            ArtFrame(panel, TinyArt.WoodTable, CameraFrameScale);
            Box<VerticalLayoutGroup>(panel, ArtPadding(TinyArt.WoodTable, CameraFrameScale), 4f, TextAnchor.UpperLeft, true);
            Fit(panel, false, true);

            var feedArea = New("FeedArea", panel.transform);
            Size(feedArea, -1f, 200f);
            var feed = FoundationBuilder.PlaceCameraFeed(cameraFeedPrefab, feedArea.transform, "CameraFeedView",
                new Vector2(273f, 200f), 2f, ThemeToken.InkBorder, 4f);
            Stretch(feed);
            var camLabel = Outlined(NoWrap(Text(feedArea.transform, "CamLabel", "CAM · 30 fps", 10f, ThemeFont.Body, 800,
                ThemeToken.Cyan)));
            TopLeft(camLabel.rectTransform, 8f, 6f, 200f, 14f);
            var dot = New("LiveDot", feedArea.transform);
            Flat(dot, CamLive, 4f).raycastTarget = false;
            TopRight(Rect(dot), 8f, 8f, 8f, 8f);

            var strip = New("LastSign", panel.transform);
            Box<HorizontalLayoutGroup>(strip, 6f, 4f, 2f, 0f, 8f, TextAnchor.MiddleLeft);
            var label = Outlined(NoWrap(Text(strip.transform, "Label", "Vừa ký", 11f, ThemeFont.Body, 600,
                ThemeToken.Parchment)));
            var glyph = Outlined(NoWrap(Text(strip.transform, "Glyph", "HELLO", 20f, ThemeFont.Pixel, 700,
                ThemeToken.White)));
            Size(New("Spacer", strip.transform), 0f, -1f, 1f);
            var badge = New("ScoreBadge", strip.transform);
            Size(badge, 30f, 30f);
            var badgeArt = ArtFrame(badge, TinyArt.TinyButtonBlue, 30f / 60f);
            var score = Outlined(NoWrap(Text(badge.transform, "Score", "92", 12f, ThemeFont.Body, 800, ThemeToken.White,
                TextAlignmentOptions.Center)));
            Stretch(score.rectTransform, 0f, -2f, 0f, 0f);

            var shortcuts = Outlined(NoWrap(Text(panel.transform, "Shortcuts", "C ẩn/hiện cam · N minimap · Tab gợi ý",
                10f, ThemeFont.Body, 400, ThemeToken.Parchment)));
            shortcuts.margin = new Vector4(Px(6f), 0f, 0f, 0f);

            Assign(screen, "cameraFeedArea", feedArea);
            Assign(screen, "cameraLabel", camLabel);
            Assign(screen, "cameraDot", dot.GetComponent<Image>());
            Assign(screen, "lastSignLabel", label);
            Assign(screen, "lastSignGlyph", glyph);
            Assign(screen, "scoreBadge", badgeArt);
            Assign(screen, "scorePassSprite", TinyArt.TinyButtonBlue.Sprite);
            Assign(screen, "scoreFailSprite", TinyArt.TinyButtonRed.Sprite);
            Assign(screen, "scoreText", score);
        }

        // ---- UITest_HUD_Explore ----

        // The test camera: orthographic size 5 at the origin; the Game view is 16:9 (1920×1080).
        private const float OrthoSize = 5f;
        private static readonly Vector3 PromptWorldOffset = new Vector3(0f, 0.9f, 0f);

        /// <summary>World point under mockup pixel (x, y) (y down) for the test camera.</summary>
        private static Vector3 MockupToWorld(float x, float y)
        {
            float halfHeight = OrthoSize, halfWidth = OrthoSize * MockupResolution.x / MockupResolution.y;
            return new Vector3((x / MockupResolution.x * 2f - 1f) * halfWidth,
                (1f - y / MockupResolution.y * 2f) * halfHeight, 0f);
        }

        private static void BuildTestScene(GameObject uiRootPrefab, GameObject hudPrefab, GameObject keyPromptPrefab,
            GameObject toastPrefab, GameObject demoPopup)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera", typeof(Camera));
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = OrthoSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = GroundStandIn; // flat stand-in for the game behind the HUD
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var service = new GameObject("CameraFeedService").AddComponent<CameraFeedService>();
            SetEnum(service, "mode", (int)CameraFeedMode.Fake);

            // Invisible points where Bà Vú, the goblin and a chest would stand. The prompt's bottom center sits
            // PromptWorldOffset above each: Bà Vú's matches the mockup bubble (left 668, width 180, ~38 high).
            var targets = new[]
            {
                PromptTarget("PromptTarget_BaVu", 668f + 90f, 304f + 38f),
                PromptTarget("PromptTarget_Goblin", 820f + 22f, 470f - 8f),
                PromptTarget("PromptTarget_Chest", 480f, 560f),
            };

            var uiRoot = UIBuilder.Instantiate(uiRootPrefab, null);
            var hudCanvas = uiRoot.transform.Find("HUDCanvas");
            var popups = uiRoot.transform.Find("PopupCanvas");
            var toasts = uiRoot.transform.Find("ToastCanvas");

            var hud = UIBuilder.Instantiate(hudPrefab, hudCanvas);
            var prompt = UIBuilder.Instantiate(keyPromptPrefab, hudCanvas);
            UIBuilder.Instantiate(toastPrefab, toasts);
            var popup = UIBuilder.Instantiate(demoPopup, popups);

            var controllerGo = new GameObject("UITestHudExplore");
            var controller = controllerGo.AddComponent<UITestHudExploreController>();
            Assign(controller, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(controller, "keyPrompt", prompt.GetComponent<KeyPrompt>());
            Assign(controller, "popup", popup.GetComponent<DemoPopupScreen>());
            Assign(controller, "help", BuildHelp(hudCanvas));
            var serialized = new SerializedObject(controller);
            var list = serialized.FindProperty("promptTargets");
            list.arraySize = targets.Length;
            for (int i = 0; i < targets.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[UI] Scene written to " + ScenePath);
        }

        private static Transform PromptTarget(string name, float mockupX, float mockupBottomY)
        {
            var target = new GameObject(name).transform;
            target.position = MockupToWorld(mockupX, mockupBottomY) - PromptWorldOffset;
            return target;
        }

        // Key list for the test scene, F1 shows it.
        private static GameObject BuildHelp(Transform hudCanvas)
        {
            var panel = New("TestHelp", hudCanvas);
            Center(Rect(panel), 520f, 210f);
            var fill = Panel(panel, ThemeToken.NightPanel, 10f, 3f, ThemeToken.CamBgAlt);
            var text = Text(fill, "Text",
                "<b>UITEST HUD_EXPLORE</b>  (F1 ẩn/hiện)\n" +
                "1 · HP −10     2 · EXP +30 (lên cấp)     3 · coin +5\n" +
                "4 · bước quest kế     5 · ký hiệu khác (đạt / trượt)\n" +
                "6 · đổi KeyPrompt (Bà Vú / goblin / rương / ẩn)\n" +
                "7 · 2 toast liên tiếp     8 · mở popup (KeyPrompt ẩn, phím khoá)\n" +
                "B / M / J · menu     C · cam     N · minimap     Esc · đóng popup",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, 16f, 14f, 16f, 14f);
            return panel;
        }
    }
}
