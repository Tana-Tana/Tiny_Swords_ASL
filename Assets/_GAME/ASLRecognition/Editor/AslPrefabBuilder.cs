using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AslRecognition.Editor
{
    /// <summary>Generates ASLRecognizerUI.prefab from code so the layout can be rebuilt at any time.
    /// After generation the prefab can be tweaked by hand as usual.</summary>
    public static class AslPrefabBuilder
    {
        private const string Root = "Assets/_GAME/ASLRecognition";
        private const string PrefabPath = Root + "/Prefabs/ASLRecognizerUI.prefab";
        private const string SettingsPath = Root + "/Settings/AslSettings.asset";

        private static readonly Color PanelColor = new Color(0.08f, 0.08f, 0.1f, 0.92f);

        [MenuItem("Tools/ASL/Build Recognizer Prefab")]
        public static void Build()
        {
            if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
            {
                EditorUtility.DisplayDialog("ASL",
                    "Import TMP Essential Resources first:\nWindow > TextMeshPro > Import TMP Essential Resources",
                    "OK");
                return;
            }

            var settings = GetOrCreateSettings();
            var root = BuildHierarchy(settings);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success) throw new InvalidOperationException("SaveAsPrefabAsset failed");
                Debug.Log($"[ASL] Prefab written to {PrefabPath}");
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static AslSettings GetOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AslSettings>(SettingsPath);
            if (settings != null) return settings;
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
            settings = ScriptableObject.CreateInstance<AslSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static GameObject BuildHierarchy(AslSettings settings)
        {
            var uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            // Root: Canvas + logic components
            var root = new GameObject("ASLRecognizerUI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var recognizer = root.AddComponent<AslRecognizer>();
            Assign(recognizer, "settings", settings);
            var logger = root.AddComponent<AslSignConsoleLogger>();
            Assign(logger, "recognizer", recognizer);

            // Panel (bottom-right)
            var panel = NewUI("Panel", root.transform, typeof(Image), typeof(VerticalLayoutGroup));
            var panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(1f, 0f);
            panelRect.anchoredPosition = new Vector2(-16f, 16f);
            panelRect.sizeDelta = new Vector2(480f, 600f);
            var panelImage = panel.GetComponent<Image>();
            panelImage.sprite = uiSprite;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = PanelColor;
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.spacing = 6f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            // Header: status dot + text
            var header = NewUI("Header", panel.transform, typeof(HorizontalLayoutGroup));
            SetHeight(header, 28f);
            var headerLayout = header.GetComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 8f;
            headerLayout.childAlignment = TextAnchor.MiddleLeft;
            headerLayout.childControlWidth = headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = headerLayout.childForceExpandHeight = false;
            var statusDot = NewUI("StatusDot", header.transform, typeof(Image)).GetComponent<Image>();
            statusDot.sprite = knob;
            var dotLayout = statusDot.gameObject.AddComponent<LayoutElement>();
            dotLayout.preferredWidth = dotLayout.preferredHeight = 14f;
            var statusText = NewText("StatusText", header.transform, "Stopped", 18f, TextAlignmentOptions.Left);
            statusText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Camera frame (black background) > CameraView (RawImage, aspect fit) > Overlay
            var cameraFrame = NewUI("CameraFrame", panel.transform, typeof(Image), typeof(RectMask2D));
            SetHeight(cameraFrame, 300f);
            cameraFrame.GetComponent<Image>().color = Color.black;
            var cameraGo = NewUI("CameraView", cameraFrame.transform, typeof(RawImage), typeof(AspectRatioFitter));
            Stretch((RectTransform)cameraGo.transform);
            var cameraView = cameraGo.GetComponent<RawImage>();
            cameraView.raycastTarget = false;
            var aspect = cameraGo.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 4f / 3f;
            var overlayGo = NewUI("LandmarkOverlay", cameraGo.transform);
            var overlayRect = (RectTransform)overlayGo.transform;
            Stretch(overlayRect);
            var overlay = overlayGo.AddComponent<LandmarkOverlay>();
            Assign(overlay, "area", overlayRect);
            Assign(overlay, "dotSprite", knob);

            // Current prediction
            var prediction = NewText("Prediction", panel.transform, "...", 34f, TextAlignmentOptions.Center);
            prediction.fontStyle = FontStyles.Bold;
            SetHeight(prediction.gameObject, 46f);

            // Mode tabs
            var modeRow = NewUI("ModeRow", panel.transform, typeof(HorizontalLayoutGroup));
            SetHeight(modeRow, 36f);
            var modeLayout = modeRow.GetComponent<HorizontalLayoutGroup>();
            modeLayout.spacing = 6f;
            modeLayout.childControlWidth = modeLayout.childControlHeight = true;
            modeLayout.childForceExpandWidth = modeLayout.childForceExpandHeight = true;
            var alphabetButton = NewButton("AlphabetButton", modeRow.transform, "Alphabet", uiSprite);
            var wordsButton = NewButton("WordsButton", modeRow.transform, "Words", uiSprite);

            // History label + scroll list
            var historyLabel = NewText("HistoryLabel", panel.transform, "Recognized", 16f, TextAlignmentOptions.Left);
            historyLabel.color = new Color(0.7f, 0.7f, 0.75f);
            SetHeight(historyLabel.gameObject, 20f);

            var scroll = NewUI("History", panel.transform, typeof(Image), typeof(ScrollRect));
            scroll.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
            var scrollLayout = scroll.AddComponent<LayoutElement>();
            scrollLayout.minHeight = 100f;
            scrollLayout.flexibleHeight = 1f;
            var viewport = NewUI("Viewport", scroll.transform, typeof(RectMask2D));
            Stretch((RectTransform)viewport.transform);
            var content = NewUI("Content", viewport.transform, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = Vector2.zero;
            var contentLayout = content.GetComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(8, 8, 4, 4);
            contentLayout.spacing = 2f;
            contentLayout.childControlWidth = contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scrollRect = scroll.GetComponent<ScrollRect>();
            scrollRect.viewport = (RectTransform)viewport.transform;
            scrollRect.content = contentRect;
            scrollRect.horizontal = false;
            var template = NewText("HistoryItemTemplate", content.transform, "A   97%   12:00:00", 20f,
                TextAlignmentOptions.Left);
            template.gameObject.SetActive(false);

            // Retry (only visible on error)
            var retryButton = NewButton("RetryButton", panel.transform, "Retry", uiSprite);
            SetHeight(retryButton.gameObject, 32f);
            retryButton.gameObject.SetActive(false);

            // View binding
            var view = root.AddComponent<AslRecognizerView>();
            Assign(view, "recognizer", recognizer);
            Assign(view, "panel", panel);
            Assign(view, "cameraView", cameraView);
            Assign(view, "cameraAspect", aspect);
            Assign(view, "overlay", overlay);
            Assign(view, "statusDot", statusDot);
            Assign(view, "statusText", statusText);
            Assign(view, "predictionText", prediction);
            Assign(view, "alphabetButton", alphabetButton);
            Assign(view, "wordsButton", wordsButton);
            Assign(view, "historyContent", contentRect);
            Assign(view, "historyItemTemplate", template);
            Assign(view, "retryButton", retryButton);

            return root;
        }

        private static GameObject NewUI(string name, Transform parent, params Type[] components)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            foreach (var type in components) go.AddComponent(type);
            return go;
        }

        private static TextMeshProUGUI NewText(string name, Transform parent, string text, float size,
            TextAlignmentOptions alignment)
        {
            var tmp = NewUI(name, parent).AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button NewButton(string name, Transform parent, string label, Sprite sprite)
        {
            var go = NewUI(name, parent, typeof(Image), typeof(Button));
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var text = NewText("Label", go.transform, label, 18f, TextAlignmentOptions.Center);
            Stretch((RectTransform)text.transform);
            return button;
        }

        private static void SetHeight(GameObject go, float height)
        {
            // No "??": in the Editor, GetComponent returns a fake-null object for missing components.
            if (!go.TryGetComponent<LayoutElement>(out var element))
                element = go.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Assign(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
                throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
