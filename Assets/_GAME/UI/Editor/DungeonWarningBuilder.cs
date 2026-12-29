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
    /// Step 7c of UI_LAYOUT_SPEC §5: Popup_DungeonWarning (DungeonWarning.dc.html, yellow / red) and the
    /// UITest_DungeonWarning scene. Rebuilding overwrites the files: change the layout here.
    /// </summary>
    public static class DungeonWarningBuilder
    {
        public const string PopupPath = UIAssetSetup.Root + "/Prefabs/Popup_DungeonWarning.prefab";
        private const string ScenePath = UIAssetSetup.Root + "/Scenes/UITest_DungeonWarning.unity";

        // Mockup px per source px.
        private const float BandScale = 0.7f;
        private const float PanelScale = 0.375f;
        private const float CardScale = 0.25f;

        private static readonly Color GroundStandIn = UITheme.Hex("#3E5A3A");

        [MenuItem("Tools/SignQuest/UI/Build Popup_DungeonWarning + UITest_DungeonWarning")]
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

            var popup = BuildPopup(cameraFeed);
            BuildTestScene(uiRoot, hud, keyPrompt, toast, popup);
        }

        // ---- Popup_DungeonWarning ----

        public static GameObject BuildPopup(GameObject cameraFeedPrefab)
        {
            var root = New("Popup_DungeonWarning", null);
            Stretch(Rect(root));
            var screen = root.AddComponent<DungeonWarningScreen>();
            SetBool(screen, "hidesHud", true); // has its own small camera

            var dim = New("Dim", root.transform, typeof(Image));
            Stretch(Rect(dim));
            Themed(dim.GetComponent<Image>(), ThemeToken.Overlay); // raycast target: blocks clicks to the game

            // top 60, centered, width 720: the risk band (a ribbon across the top), then the paper body.
            var panel = New("Panel", root.transform);
            TopCenter(Rect(panel), 60f, 720f, 560f);
            Box<VerticalLayoutGroup>(panel, 0f, 0f, 0f, 0f, 0f, TextAnchor.UpperCenter, true);
            Fit(panel, false, true);

            BuildBand(panel.transform, screen);
            var body = New("Body", panel.transform);
            ArtFrame(body, TinyArt.Paper, PanelScale);
            Box<VerticalLayoutGroup>(body, ArtPadding(TinyArt.Paper, PanelScale, 24f, 18f), 16f, TextAnchor.UpperLeft, true);
            BuildDungeon(body.transform, screen);
            BuildConsequences(body.transform, screen);
            BuildAnswers(body.transform, screen, cameraFeedPrefab);
            root.SetActive(false);
            return SavePrefab(root, PopupPath);
        }

        // "!" + headline (28) over the sub line (13), on the red or yellow big ribbon.
        private static void BuildBand(Transform parent, DungeonWarningScreen screen)
        {
            var band = New("Band", parent);
            var art = ArtFrame(band, TinyArt.RibbonRed, BandScale);
            Box<HorizontalLayoutGroup>(band, ArtPadding(TinyArt.RibbonRed, BandScale, 10f, 2f), 12f, TextAnchor.MiddleLeft);
            Size(band, -1f, ArtSize(TinyArt.RibbonRed, BandScale).y);

            // No warning icon in the packs: a big outlined "!" stands in.
            var icon = Outlined(NoWrap(Text(band.transform, "PH_IconWarning", "!", 44f, ThemeFont.Pixel, 700,
                ThemeToken.White, TextAlignmentOptions.Center)));
            Size(icon.gameObject, 22f, -1f);
            var column = New("Text", band.transform);
            Box<VerticalLayoutGroup>(column, 0f, 0f, 0f, 0f, 0f, TextAnchor.MiddleLeft);
            var headline = Outlined(NoWrap(Text(column.transform, "Headline", "RẤT NGUY HIỂM", 26f, ThemeFont.Body, 800,
                ThemeToken.White)));
            var subline = Outlined(NoWrap(Text(column.transform, "Subline", "Thiếu từ 3 Lv trở lên · không chặn cứng", 13f,
                ThemeFont.Body, 600, ThemeToken.White)));

            Assign(screen, "bandRibbon", art);
            Assign(screen, "redRibbon", TinyArt.RibbonRed.Sprite);
            Assign(screen, "yellowRibbon", TinyArt.RibbonYellow.Sprite);
            Assign(screen, "headline", headline);
            Assign(screen, "subline", subline);
        }

        // "D1 · Hầm Rễ Cây" | quest; recommended / current level / reward in three boxes.
        private static void BuildDungeon(Transform parent, DungeonWarningScreen screen)
        {
            var row = New("TitleRow", parent);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 8f, TextAnchor.LowerLeft);
            var name = NoWrap(Text(row.transform, "Name", "D1 · Hầm Rễ Cây", 26f, ThemeFont.Body, 800, ThemeToken.Ink));
            Size(name.gameObject, 0f, -1f, 1f);
            var quest = NoWrap(Text(row.transform, "Quest", "M08 · Thử thách thứ nhất", 13f, ThemeFont.Body, 400,
                ThemeToken.InkMuted, TextAlignmentOptions.BottomRight));

            var levels = New("Levels", parent);
            Box<HorizontalLayoutGroup>(levels, 0f, 0f, 0f, 0f, 10f, TextAnchor.UpperLeft, true);
            var recommended = LevelBox(levels.transform, "Recommended", "KHUYẾN NGHỊ", "Lv 4");
            var current = LevelBox(levels.transform, "Current", "PIM HIỆN TẠI", "Lv 1");
            var rewardBox = Card(levels.transform, "Reward", null);
            Caption(rewardBox.transform, "THƯỞNG");
            var reward = NoWrap(Text(rewardBox.transform, "Value", "100 coin · 300 EXP", 14f, ThemeFont.Body, 800,
                ThemeToken.Ink));
            var extra = NoWrap(Text(rewardBox.transform, "Extra", "Ấn Đất", 12f, ThemeFont.Body, 400, ThemeToken.Ink));

            Assign(screen, "dungeonName", name);
            Assign(screen, "quest", quest);
            Assign(screen, "recommended", recommended);
            Assign(screen, "current", current);
            Assign(screen, "currentColor", current.GetComponent<ThemeColor>());
            Assign(screen, "reward", reward);
            Assign(screen, "rewardExtra", extra);
        }

        private static TextMeshProUGUI LevelBox(Transform parent, string name, string caption, string value)
        {
            var box = Card(parent, name, null);
            Caption(box.transform, caption);
            return NoWrap(Text(box.transform, "Value", value, 26f, ThemeFont.Pixel, 700, ThemeToken.Ink));
        }

        // Monster damage (red), EXP bonus (teal), signs needed (plain).
        private static void BuildConsequences(Transform parent, DungeonWarningScreen screen)
        {
            var row = New("Consequences", parent);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 10f, TextAnchor.UpperLeft, true);

            var damageBox = Card(row.transform, "Damage", ThemeToken.HpRed);
            var damage = NoWrap(Text(damageBox.transform, "Value", "Sát thương quái ×1,45", 13f, ThemeFont.Body, 800,
                ThemeToken.Ink));
            var gap = NoWrap(Text(damageBox.transform, "Note", "thiếu 3 Lv", 12f, ThemeFont.Body, 400, ThemeToken.Ink));

            var expBox = Card(row.transform, "Exp", ThemeToken.Teal);
            var exp = NoWrap(Text(expBox.transform, "Value", "EXP thưởng +30%", 13f, ThemeFont.Body, 800, ThemeToken.Ink));
            NoWrap(Text(expBox.transform, "Note", "bù cho độ khó", 12f, ThemeFont.Body, 400, ThemeToken.Ink));

            var signsBox = Card(row.transform, "Signs", null);
            var signs = Text(signsBox.transform, "Value", "Ký hiệu cần: rune A–I, OPEN, HOT", 12f, ThemeFont.Body, 400,
                ThemeToken.Ink);

            Assign(screen, "damage", damage);
            Assign(screen, "gap", gap);
            Assign(screen, "expBonus", exp);
            Assign(screen, "signs", signs);
        }

        // YES (frame red when dangerous) | NO (teal: the safe answer) | small camera 170×112.
        private static void BuildAnswers(Transform parent, DungeonWarningScreen screen, GameObject cameraFeedPrefab)
        {
            var row = New("Answers", parent);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 12f, TextAnchor.UpperLeft, true);

            var yes = Answer(row.transform, "Yes", ThemeToken.HpRed, out var yesHighlight);
            var top = New("Top", yes.transform);
            Box<HorizontalLayoutGroup>(top, 0f, 0f, 0f, 0f, 8f, TextAnchor.MiddleLeft);
            var yesGlyph = NoWrap(Text(top.transform, "Glyph", "YES", 28f, ThemeFont.Pixel, 700, ThemeToken.Ink));
            Size(yesGlyph.gameObject, 0f, -1f, 1f);
            var yesCount = NoWrap(Text(top.transform, "Count", "ký 2 lần · 0/2", 12f, ThemeFont.Body, 800, ThemeToken.Ink,
                TextAlignmentOptions.Right));
            Text(yes.transform, "Meaning", "Vẫn vào hầm", 12f, ThemeFont.Body, 400, ThemeToken.Ink);

            var no = Answer(row.transform, "No", ThemeToken.Teal, out var noHighlight);
            NoWrap(Text(no.transform, "Glyph", "NO", 28f, ThemeFont.Pixel, 700, ThemeToken.Teal));
            Text(no.transform, "Meaning", "Quay lại · dọn trại quái, mở rương để lên cấp", 12f, ThemeFont.Body, 400,
                ThemeToken.Ink);

            var camera = New("Camera", row.transform);
            Size(camera, 170f, 112f);
            var feed = FoundationBuilder.PlaceCameraFeed(cameraFeedPrefab, camera.transform, "CameraFeedView",
                new Vector2(170f, 112f), 3f, ThemeToken.InkBorder, 10f);
            Stretch(feed);
            var label = Outlined(NoWrap(Text(camera.transform, "Label", "CAM", 9f, ThemeFont.Body, 800, ThemeToken.Cyan)));
            TopLeft(label.rectTransform, 8f, 5f, 60f, 12f);

            Assign(screen, "yesButton", yes.GetComponent<Button>());
            Assign(screen, "yesRim", yes.transform.Find("Rim").GetComponent<ThemeColor>());
            Assign(screen, "yesCount", yesCount);
            Assign(screen, "yesHighlight", yesHighlight);
            Assign(screen, "noButton", no.GetComponent<Button>());
            Assign(screen, "noHighlight", noHighlight);
        }

        /// <summary>Clickable answer card (flex 1): paper, a colored frame, and a gold glow while it is recognized.</summary>
        private static GameObject Answer(Transform parent, string name, ThemeToken rim, out GameObject highlight)
        {
            var card = Card(parent, name, rim);
            var paper = card.transform.Find("Art").GetComponent<Image>();
            paper.raycastTarget = true;
            highlight = New("Highlight", card.transform);
            Rounded(highlight, ThemeToken.Gold, 14f).raycastTarget = false;
            Stretch(Rect(highlight), -7f, -7f, -7f, -7f);
            Ignore(highlight);
            highlight.transform.SetAsFirstSibling();
            highlight.SetActive(false);

            var button = card.AddComponent<Button>();
            button.targetGraphic = paper;
            var colors = button.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            return card;
        }

        /// <summary>Paper box (flex 1) with an optional colored frame; content goes in its vertical layout.</summary>
        private static GameObject Card(Transform parent, string name, ThemeToken? rim)
        {
            var card = New(name, parent);
            Size(card, 0f, -1f, 1f);
            ArtFrame(card, TinyArt.Paper, CardScale);
            if (rim.HasValue)
            {
                var frame = New("Rim", card.transform);
                Rounded(frame, rim.Value, 10f).raycastTarget = false;
                Stretch(Rect(frame), -3f, -3f, -3f, -3f);
                Ignore(frame);
                frame.transform.SetAsFirstSibling();
            }
            Box<VerticalLayoutGroup>(card, ArtPadding(TinyArt.Paper, CardScale, 12f, 8f), 2f, TextAnchor.MiddleLeft, true);
            return card;
        }

        private static void Caption(Transform parent, string text) =>
            NoWrap(Text(parent, "Caption", text, 11f, ThemeFont.Body, 800, ThemeToken.InkMutedAlt));

        // ---- UITest_DungeonWarning ----

        private static void BuildTestScene(GameObject uiRootPrefab, GameObject hudPrefab, GameObject keyPromptPrefab,
            GameObject toastPrefab, GameObject popupPrefab)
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

            // Invisible point at the dungeon door (a little above the center).
            var target = new GameObject("DungeonDoor").transform;
            target.position = new Vector3(0f, 0.6f, 0f);

            var uiRoot = UIBuilder.Instantiate(uiRootPrefab, null);
            var hudCanvas = uiRoot.transform.Find("HUDCanvas");
            var hud = UIBuilder.Instantiate(hudPrefab, hudCanvas);
            var prompt = UIBuilder.Instantiate(keyPromptPrefab, hudCanvas);
            var toastCanvas = uiRoot.transform.Find("ToastCanvas");
            UIBuilder.Instantiate(toastPrefab, toastCanvas);
            var popup = UIBuilder.Instantiate(popupPrefab, uiRoot.transform.Find("PopupCanvas"));

            var controller = new GameObject("UITestDungeonWarning").AddComponent<UITestDungeonWarningController>();
            Assign(controller, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(controller, "keyPrompt", prompt.GetComponent<KeyPrompt>());
            Assign(controller, "target", target);
            Assign(controller, "warning", popup.GetComponent<DungeonWarningScreen>());
            Assign(controller, "help", BuildHelp(toastCanvas));

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[UI] Scene written to " + ScenePath);
        }

        private static GameObject BuildHelp(Transform canvas)
        {
            var panel = New("TestHelp", canvas);
            Center(Rect(panel), 540f, 170f);
            ArtFrame(panel, TinyArt.SpecialPaper, PanelScale);
            var pad = ArtPadding(TinyArt.SpecialPaper, PanelScale, 14f, 8f);
            var text = Text(panel.transform, "Text",
                "<b>UITEST DUNGEONWARNING</b>  (F1 ẩn/hiện)\n" +
                "E · vào hầm D1 với Pim Lv 1 (đỏ)     Y · với Pim Lv 3 (vàng)\n" +
                "1 · ký YES (đỏ cần 2 lần)     2 hoặc Esc · NO, quay lại\n" +
                "H · giả lập model đang thấy lựa chọn kế",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, pad.x, pad.y, pad.z, pad.w);
            panel.SetActive(false);
            return panel;
        }
    }
}
