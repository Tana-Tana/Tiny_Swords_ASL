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
    /// Step 7a of UI_LAYOUT_SPEC §5: Banner_NewArea (NewLocation.dc.html) and the UITest_NewArea scene.
    /// Rebuilding overwrites the files: change the layout here.
    /// </summary>
    public static class NewAreaBuilder
    {
        public const string BannerPath = UIAssetSetup.Root + "/Prefabs/Banner_NewArea.prefab";
        private const string ScenePath = UIAssetSetup.Root + "/Scenes/UITest_NewArea.unity";

        // Mockup px per source px.
        private const float PanelScale = 0.375f;
        private const float CardScale = 0.25f;
        private const float RibbonScale = 0.45f;

        private const int PrebuiltPoints = 4;

        private static readonly Color GroundStandIn = UITheme.Hex("#74A85C");

        // Icons per AreaPointKind: Place, Npc, Guard, Chest.
        private static readonly TinyArt[] KindIcons =
        {
            new TinyArt("Assets/Tiny Swords/Buildings/Blue Buildings/House1.png"),
            TinyArt.Avatar,
            new TinyArt("Assets/Tiny Swords/UI Elements/Icons/Icon_06.png"),
            TinyArt.ChestClosed,
        };

        [MenuItem("Tools/SignQuest/UI/Build Banner_NewArea + UITest_NewArea")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var uiRoot = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.UIRootPath);
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.HudPath);
            var toast = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.ToastPath);
            if (uiRoot == null || hud == null || toast == null)
            {
                Debug.LogError("[UI] Build Foundation and HUD_Explore first");
                return;
            }

            var banner = BuildBanner();
            BuildTestScene(uiRoot, hud, toast, banner);
        }

        // ---- Banner_NewArea ----

        public static GameObject BuildBanner()
        {
            var root = New("Banner_NewArea", null);
            Stretch(Rect(root));
            var group = root.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; // never blocks input
            group.interactable = false;
            var banner = root.AddComponent<NewAreaBanner>();
            SetBool(banner, "usesStack", false);
            SetBool(banner, "blocksGameplayInput", false);
            SetBool(banner, "closeOnEscape", false);
            Assign(banner, "group", group);

            // rgba(12,16,26,0.28): the overlay token at 0.62, scaled down.
            var dim = New("Dim", root.transform, typeof(Image));
            Stretch(Rect(dim));
            Themed(dim.GetComponent<Image>(), ThemeToken.Overlay, 0.28f / 0.62f).raycastTarget = false;

            BuildTitle(root.transform, banner);
            BuildPoints(root.transform, banner);
            root.SetActive(false);
            return SavePrefab(root, BannerPath);
        }

        // top 64, centered, gap 6: "VÙNG MỚI" ribbon, the name (64px), subtitle.
        private static void BuildTitle(Transform parent, NewAreaBanner banner)
        {
            var title = New("Title", parent);
            TopStretch(Rect(title), 0f, 64f, 0f, 140f);
            Box<VerticalLayoutGroup>(title, 0f, 0f, 0f, 0f, 6f, TextAnchor.UpperCenter);

            var badge = SmallRibbon(title.transform, "Badge", RibbonScale, 6f, TinyArt.SmallRibbonYellow);
            NoWrap(Text(badge.transform, "Text", "VÙNG MỚI", 16f, ThemeFont.Body, 800, ThemeToken.Ink));
            var name = Outlined(NoWrap(Text(title.transform, "Name", "Lâu đài Bình Minh", 64f, ThemeFont.Body, 800,
                ThemeToken.White, TextAlignmentOptions.Top)));
            var subtitle = Outlined(NoWrap(Text(title.transform, "Subtitle", "Plateau phía bắc làng · Chương 1", 16f,
                ThemeFont.Body, 600, ThemeToken.White, TextAlignmentOptions.Top)));

            Assign(banner, "areaName", name);
            Assign(banner, "subtitle", subtitle);
        }

        // bottom 40, centered, width 900: "Ở ĐÂY CÓ" + hide hint, 4-column grid of points, map note.
        private static void BuildPoints(Transform parent, NewAreaBanner banner)
        {
            var panel = New("Points", parent);
            var rt = Rect(panel);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = Px(900f, 200f);
            rt.anchoredPosition = Px(0f, 40f);
            ArtFrame(panel, TinyArt.Paper, PanelScale);
            Box<VerticalLayoutGroup>(panel, ArtPadding(TinyArt.Paper, PanelScale, 20f, 12f), 12f, TextAnchor.UpperLeft, true);
            Fit(panel, false, true);

            var header = New("Header", panel.transform);
            Box<HorizontalLayoutGroup>(header, 0f, 0f, 0f, 0f, 8f, TextAnchor.MiddleLeft);
            var caption = NoWrap(Text(header.transform, "Caption", "Ở ĐÂY CÓ", 12f, ThemeFont.Body, 800,
                ThemeToken.InkMutedAlt));
            Size(caption.gameObject, 0f, -1f, 1f);
            var hint = NoWrap(Text(header.transform, "HideHint", "Tự ẩn sau 4 s · Enter để đóng", 12f, ThemeFont.Body, 400,
                ThemeToken.InkMuted, TextAlignmentOptions.Right));

            var grid = New("Grid", panel.transform);
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.spacing = Px(10f, 10f);
            layout.cellSize = Px(205f, 90f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;
            grid.AddComponent<FlexibleGridColumns>();

            string[] names = { "Học Viện Phép", "Pháp sư Lam", "Lính gác cổng", "Rương ẩn ×1" };
            string[] details = { "Dạy chữ A–I", "Giao quest M05, M06", "Ký POLICE rồi PLEASE", "Gần stairs phía nam" };
            var serialized = new SerializedObject(banner);
            var list = serialized.FindProperty("points");
            list.arraySize = PrebuiltPoints;
            for (int i = 0; i < PrebuiltPoints; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue =
                    PointCard(grid.transform, i == 0 ? "Point" : $"Point ({i})", names[i], details[i], i);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var footer = New("Footer", panel.transform);
            Box<HorizontalLayoutGroup>(footer, 0f, 0f, 0f, 0f, 10f, TextAnchor.MiddleLeft);
            var note = Text(footer.transform, "Note", "Các điểm trên đã được đánh dấu lên minimap và bản đồ (M).", 13f,
                ThemeFont.Body, 400, ThemeToken.Ink);
            Size(note.gameObject, 0f, -1f, 1f);
            var added = NoWrap(Text(footer.transform, "Added", "Đã thêm vào bản đồ", 12f, ThemeFont.Body, 800,
                ThemeToken.Teal, TextAlignmentOptions.Right));

            Assign(banner, "pointsPanel", panel);
            Assign(banner, "hideHint", hint);
            Assign(banner, "mapNote", footer);
        }

        /// <summary>Paper card: 32px icon, name 14/800, detail 12. The hidden chest is dimmed by the view.</summary>
        private static AreaPointCard PointCard(Transform parent, string name, string title, string detail, int kind)
        {
            var card = New(name, parent);
            var paper = ArtFrame(card, TinyArt.Paper, CardScale);
            Box<VerticalLayoutGroup>(card, ArtPadding(TinyArt.Paper, CardScale, 12f, 8f), 4f, TextAnchor.UpperLeft, true);

            // In a row so the icon stays at the left (the card stretches its children across).
            var iconRow = New("IconRow", card.transform);
            Box<HorizontalLayoutGroup>(iconRow, 0f, 0f, 0f, 0f, 0f, TextAnchor.MiddleLeft);
            var icon = New("Icon", iconRow.transform, typeof(Image)).GetComponent<Image>();
            icon.sprite = KindIcons[kind].Sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Size(icon.gameObject, 32f, 32f);
            var titleText = NoWrap(Text(card.transform, "Title", title, 14f, ThemeFont.Body, 800, ThemeToken.Ink));
            titleText.overflowMode = TextOverflowModes.Ellipsis;
            var detailText = Text(card.transform, "Detail", detail, 12f, ThemeFont.Body, 400, ThemeToken.InkMuted);

            var view = card.AddComponent<AreaPointCard>();
            Assign(view, "paper", paper);
            Assign(view, "icon", icon);
            Assign(view, "title", titleText);
            Assign(view, "detail", detailText);
            var serialized = new SerializedObject(view);
            var icons = serialized.FindProperty("kindIcons");
            icons.arraySize = KindIcons.Length;
            for (int i = 0; i < KindIcons.Length; i++) icons.GetArrayElementAtIndex(i).objectReferenceValue = KindIcons[i].Sprite;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ---- UITest_NewArea ----

        private static void BuildTestScene(GameObject uiRootPrefab, GameObject hudPrefab, GameObject toastPrefab,
            GameObject bannerPrefab)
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
            var hudCanvas = uiRoot.transform.Find("HUDCanvas");
            var hud = UIBuilder.Instantiate(hudPrefab, hudCanvas);
            var banner = UIBuilder.Instantiate(bannerPrefab, hudCanvas);
            var toastCanvas = uiRoot.transform.Find("ToastCanvas");
            UIBuilder.Instantiate(toastPrefab, toastCanvas);

            var controller = new GameObject("UITestNewArea").AddComponent<UITestNewAreaController>();
            Assign(controller, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(controller, "banner", banner.GetComponent<NewAreaBanner>());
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
                "<b>UITEST NEWAREA</b>  (F1 ẩn/hiện)\n" +
                "V · vào Lâu đài Bình Minh     G · vào Trại quái Tây\n" +
                "Banner tự ẩn sau 4 s (thời gian thật) · Enter để đóng sớm\n" +
                "Không chặn input: phím HUD (C, N, B…) vẫn chạy",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, pad.x, pad.y, pad.z, pad.w);
            panel.SetActive(false);
            return panel;
        }
    }
}
