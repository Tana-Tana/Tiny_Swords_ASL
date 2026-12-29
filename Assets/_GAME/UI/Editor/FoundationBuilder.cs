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
    /// Step 1 of UI_LAYOUT_SPEC §5: CameraFeedView prefab, UIRoot prefab (3 canvases + UIScreenStack) and the
    /// UITest_Foundation scene. Rebuilding overwrites these files, so tweak the builder rather than the prefabs
    /// while the layout is still changing.
    /// </summary>
    public static class FoundationBuilder
    {
        public const string CameraFeedViewPath = UIAssetSetup.Root + "/Prefabs/Shared/CameraFeedView.prefab";
        public const string UIRootPath = UIAssetSetup.Root + "/Prefabs/UIRoot.prefab";
        public const string DemoPopupPath = UIAssetSetup.Root + "/TestScenes/Popup_Demo.prefab";
        private const string ScenePath = UIAssetSetup.Root + "/Scenes/UITest_Foundation.unity";

        // Mockup px per source px of the demo popup's paper.
        private const float PopupPaperScale = 0.375f;

        [MenuItem("Tools/SignQuest/UI/Build Foundation + UITest_Foundation")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var cameraFeed = BuildCameraFeedView();
            var uiRoot = BuildUIRoot();
            var demoPopup = BuildDemoPopup();
            BuildTestScene(cameraFeed, uiRoot, demoPopup);
        }

        // ---- CameraFeedView ----

        public static GameObject BuildCameraFeedView()
        {
            var root = New("CameraFeedView", null);
            Rect(root).sizeDelta = Px(288f, 216f);
            var viewport = Panel(root, ThemeToken.CamBg, 12f, 3f, ThemeToken.InkBorder);
            viewport.name = "Viewport";
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            var feed = New("Feed", viewport, typeof(RawImage)).GetComponent<RawImage>();
            feed.raycastTarget = false;
            Stretch(feed.rectTransform);

            var overlay = New("HandOverlay", viewport).AddComponent<HandLandmarkOverlay>();
            Stretch(overlay.rectTransform);
            Themed(overlay, ThemeToken.Cyan);
            SetFloat(overlay, "boneWidth", Px(3f));
            SetFloat(overlay, "jointSize", Px(7f));

            var status = New("Status", viewport, typeof(Image));
            Stretch(Rect(status));
            Themed(status.GetComponent<Image>(), ThemeToken.CamBg, 0.85f);
            var statusText = Text(status.transform, "StatusText", "Camera đang tắt", 12f, ThemeFont.Body, 600,
                ThemeToken.Parchment, TextAlignmentOptions.Center);
            Stretch(statusText.rectTransform, 10f, 10f, 10f, 34f);
            // Error messages are long and some camera boxes are small (170×112).
            statusText.enableAutoSizing = true;
            statusText.fontSizeMin = Px(8f);
            statusText.fontSizeMax = Px(12f);
            var retry = FlatButton(status.transform, "RetryButton", "Thử lại (R)", new Vector2(96f, 24f), ThemeToken.Teal,
                ThemeToken.Teal, 0f, 6f, ThemeToken.Parchment, 11f, 600);
            var retryRect = Rect(retry.gameObject);
            retryRect.anchorMin = retryRect.anchorMax = retryRect.pivot = new Vector2(0.5f, 0f);
            retryRect.anchoredPosition = Px(0f, 6f);
            retry.gameObject.SetActive(false);
            status.SetActive(false);

            var view = root.AddComponent<CameraFeedView>();
            Assign(view, "feed", feed);
            Assign(view, "overlay", overlay);
            Assign(view, "statusGroup", status);
            Assign(view, "statusText", statusText);
            Assign(view, "retryButton", retry);
            return SavePrefab(root, CameraFeedViewPath);
        }

        /// <summary>
        /// Places a CameraFeedView instance with the frame of one mockup: size, <c>border</c> width and color,
        /// <c>border-radius</c>, background. Position it afterwards with the placement helpers.
        /// </summary>
        public static RectTransform PlaceCameraFeed(GameObject prefab, Transform parent, string name, Vector2 size,
            float borderWidth, ThemeToken border, float radius, ThemeToken background = ThemeToken.CamBg)
        {
            var instance = UIBuilder.Instantiate(prefab, parent);
            instance.name = name;
            var rt = Rect(instance);
            rt.sizeDelta = Px(size);
            Rounded(instance, border, radius);
            var viewport = (RectTransform)instance.transform.Find("Viewport");
            Rounded(viewport.gameObject, background, Mathf.Max(0f, radius - borderWidth));
            Stretch(viewport, borderWidth, borderWidth, borderWidth, borderWidth);
            return rt;
        }

        // ---- UIRoot ----

        public static GameObject BuildUIRoot()
        {
            var root = new GameObject("UIRoot");
            root.AddComponent<UIScreenStack>();
            Canvas("HUDCanvas", root.transform, 0);
            Canvas("PopupCanvas", root.transform, 10);
            Canvas("ToastCanvas", root.transform, 20);
            return SavePrefab(root, UIRootPath);
        }

        // ---- Demo popup (test scene only) ----

        private static GameObject BuildDemoPopup()
        {
            var root = New("Popup_Demo", null);
            Stretch(Rect(root));

            var dim = New("Dim", root.transform, typeof(Image));
            Stretch(Rect(dim));
            Themed(dim.GetComponent<Image>(), ThemeToken.Overlay); // raycast target: blocks clicks behind

            var panel = New("Panel", root.transform);
            Center(Rect(panel), 520f, 240f);
            ArtFrame(panel, TinyArt.Paper, PopupPaperScale);
            var pad = ArtPadding(TinyArt.Paper, PopupPaperScale, 22f, 16f);

            var title = Text(panel.transform, "Title", "POPUP", 26f, ThemeFont.Pixel, 700, ThemeToken.Ink);
            TopLeft(title.rectTransform, pad.x, pad.y, 520f - pad.x - pad.z, 34f);
            var body = Text(panel.transform, "Body", "…", 14f, ThemeFont.Body, 400, ThemeToken.Ink);
            TopLeft(body.rectTransform, pad.x, pad.y + 44f, 520f - pad.x - pad.z, 90f);
            var close = ArtButton(panel.transform, "CloseButton", "Esc · đóng", TinyArt.BigButtonRed, 0.25f, 36f);
            BottomRight((RectTransform)close.transform, pad.z, pad.w, 120f, 36f);
            Fit(close.gameObject, true, false);

            var screen = root.AddComponent<DemoPopupScreen>();
            Assign(screen, "title", title);
            Assign(screen, "body", body);
            Assign(screen, "closeButton", close);
            root.SetActive(false);
            return SavePrefab(root, DemoPopupPath);
        }

        // ---- UITest_Foundation ----

        private static void BuildTestScene(GameObject cameraFeed, GameObject uiRootPrefab, GameObject demoPopup)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera", typeof(Camera));
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UITheme.Hex("#5E8A50"); // flat stand-in for the game behind the UI
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var service = new GameObject("CameraFeedService").AddComponent<CameraFeedService>();
            SetEnum(service, "mode", (int)CameraFeedMode.Fake);

            var uiRoot = UIBuilder.Instantiate(uiRootPrefab, null);
            var hud = uiRoot.transform.Find("HUDCanvas");
            var popups = uiRoot.transform.Find("PopupCanvas");

            // Camera views at the mockup sizes: Combat (large), Dialogue (medium), HUD (small).
            Label(hud, "CAM lớn 520×390 · viền vàng 4 (Combat)", 24f, 130f);
            TopLeft(PlaceCameraFeed(cameraFeed, hud, "CameraFeed_Large", new Vector2(520f, 390f), 4f, ThemeToken.Gold,
                14f, ThemeToken.CamBgAlt), 24f, 150f, 520f, 390f);
            Label(hud, "CAM vừa 312×290 (Dialogue)", 640f, 390f);
            BottomRight(PlaceCameraFeed(cameraFeed, hud, "CameraFeed_Medium", new Vector2(312f, 290f), 4f,
                ThemeToken.InkBorder, 14f), 328f, 20f, 312f, 290f);
            Label(hud, "CAM nhỏ 288×216 (HUD)", 972f, 464f);
            BottomRight(PlaceCameraFeed(cameraFeed, hud, "CameraFeed_Small", new Vector2(288f, 216f), 3f,
                ThemeToken.InkBorder, 12f), 20f, 20f, 288f, 216f);

            var controller = BuildControlPanel(hud);
            BuildFontSample(hud);

            var popupA = UIBuilder.Instantiate(demoPopup, popups);
            popupA.name = "Popup_DemoA";
            var popupB = UIBuilder.Instantiate(demoPopup, popups);
            popupB.name = "Popup_DemoB";
            ((RectTransform)popupB.transform.Find("Panel")).anchoredPosition = Px(60f, -60f);
            Assign(controller, "popupA", popupA.GetComponent<DemoPopupScreen>());
            Assign(controller, "popupB", popupB.GetComponent<DemoPopupScreen>());

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[UI] Scene written to " + ScenePath);
        }

        private static UITestFoundationController BuildControlPanel(Transform hud)
        {
            var panel = New("ControlPanel", hud);
            TopLeft(Rect(panel), 24f, 20f, 540f, 100f);
            var fill = Panel(panel, ThemeToken.NightPanel, 10f, 3f, ThemeToken.CamBgAlt);
            Box<VerticalLayoutGroup>(fill.gameObject, 14f, 14f, 10f, 10f, 6f, TextAnchor.UpperLeft, true);

            var title = Text(fill, "Title", "UITEST FOUNDATION", 20f, ThemeFont.Pixel, 700, ThemeToken.Gold);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            var status = Text(fill, "Status", "…", 12f, ThemeFont.Body, 600, ThemeToken.Parchment);
            status.textWrappingMode = TextWrappingModes.NoWrap;

            var row = New("Buttons", fill);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 6f, TextAnchor.UpperLeft);
            Button Small(string name, string label) => FlatButton(row.transform, name, label, new Vector2(122f, 30f),
                ThemeToken.NightPanelAlt, ThemeToken.Parchment, 2f, 8f, ThemeToken.Parchment, 12f, 600);

            var controller = panel.AddComponent<UITestFoundationController>();
            Assign(controller, "statusText", status);
            Assign(controller, "openAButton", Small("OpenA", "1 · Popup A"));
            Assign(controller, "openBButton", Small("OpenB", "2 · Popup B"));
            Assign(controller, "cameraStateButton", Small("CameraState", "C · Trạng thái cam"));
            Assign(controller, "handButton", Small("Hand", "H · Ẩn/hiện tay"));
            return controller;
        }

        // Vietnamese diacritics check (UI_LAYOUT_SPEC §1.2) and the pixel font.
        private static void BuildFontSample(Transform hud)
        {
            var panel = New("FontSample", hud);
            TopRight(Rect(panel), 24f, 20f, 660f, 190f);
            var fill = Panel(panel, ThemeToken.Parchment, 12f, 3f, ThemeToken.InkBorder);
            DropShadow(panel.GetComponent<Image>(), UITheme.Default.inkBorder, 4f);
            Box<VerticalLayoutGroup>(fill.gameObject, 14f, 14f, 10f, 10f, 4f, TextAnchor.UpperLeft, true);

            Text(fill, "Pixel", "SIGN STANCE · HELLO · T · APPLE · 92", 24f, ThemeFont.Pixel, 700, ThemeToken.Ink);
            Text(fill, "Body400", "400 · Ký để ra đòn · Giữ tay yên 0,4 s · Đã thêm vào Sổ HUNGRY", 14f,
                ThemeFont.Body, 400, ThemeToken.Ink);
            Text(fill, "Body600", "600 · Sổ Ký Hiệu · Trạm Luyện Tập · Đền Ghi Nhớ · Cảnh báo hầm", 14f,
                ThemeFont.Body, 600, ThemeToken.Ink);
            Text(fill, "Body800", "800 · NHÂN VẬT MỚI · KÝ HIỆU MỚI · VÙNG MỚI · Ở ĐÂY CÓ", 14f,
                ThemeFont.Body, 800, ThemeToken.Ink);
            Text(fill, "AllMarks", "ẮẰẲẴẶ ẤẦẨẪẬ ỀỂỄỆ ỐỒỔỖỘ ỚỜỞỠỢ ỨỪỬỮỰ ỲỴỶỸ Đđ ắằẳẵặ ếềểễệ ịỉĩ ọỏõ ướừửữự", 13f,
                ThemeFont.Body, 400, ThemeToken.InkMuted);
        }

        private static void Label(Transform parent, string text, float left, float top)
        {
            var label = Text(parent, "Label", text, 12f, ThemeFont.Body, 600, ThemeToken.White);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            TopLeft(label.rectTransform, left, top, 400f, 18f);
        }
    }
}
