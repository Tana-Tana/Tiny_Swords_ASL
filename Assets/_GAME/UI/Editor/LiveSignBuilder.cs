using SignQuest.UI.TestScenes;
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
    /// UITest_LiveSign: the HUD and every signing popup with the real recognizer (SignInput prefab instead of the
    /// fake camera), to play test attempts and scores with a webcam. Uses the prefabs of the other builders;
    /// rebuilding overwrites the scene.
    /// </summary>
    public static class LiveSignBuilder
    {
        private const string ScenePath = UIAssetSetup.Root + "/Scenes/UITest_LiveSign.unity";
        private static readonly Color GroundStandIn = UITheme.Hex("#74A85C");

        [MenuItem("Tools/SignQuest/UI/Build UITest_LiveSign")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var paths = new[]
            {
                FoundationBuilder.UIRootPath, HudExploreBuilder.HudPath, HudExploreBuilder.ToastPath,
                LearnSignBuilder.PopupPath, PracticeBuilder.PopupPath, EncounterBuilder.PopupPath,
                DialogueBuilder.PopupPath, ShrineBuilder.PopupPath, DungeonWarningBuilder.PopupPath,
                SignInputBuilder.PrefabPath,
            };
            var prefabs = new GameObject[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                prefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                if (prefabs[i] != null) continue;
                Debug.LogError($"[UI] {paths[i]} missing: run its Tools/SignQuest/UI builder first " +
                               "(Foundation, HUD_Explore, the six popups, SignInput Prefab)");
                return;
            }
            BuildScene(prefabs);
        }

        private static void BuildScene(GameObject[] p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // After NewScene: it unloads unused assets, which would invalidate a library loaded before.
            var library = SignVideoLibraryBuilder.Build();

            var cameraGo = new GameObject("Main Camera", typeof(Camera));
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = GroundStandIn; // flat stand-in for the game behind the UI
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            UIBuilder.Instantiate(p[9], null); // SignInput: recognizer + CameraFeedService + SignInputService

            var uiRoot = UIBuilder.Instantiate(p[0], null);
            var hudCanvas = uiRoot.transform.Find("HUDCanvas");
            var popups = uiRoot.transform.Find("PopupCanvas");
            var hud = UIBuilder.Instantiate(p[1], hudCanvas);
            UIBuilder.Instantiate(p[2], uiRoot.transform.Find("ToastCanvas"));
            var learn = UIBuilder.Instantiate(p[3], popups);
            var practice = UIBuilder.Instantiate(p[4], popups);
            var encounter = UIBuilder.Instantiate(p[5], popups);
            var dialogue = UIBuilder.Instantiate(p[6], popups);
            var shrine = UIBuilder.Instantiate(p[7], popups);
            var warning = UIBuilder.Instantiate(p[8], popups);
            // The lesson opens over the dialogue, so it must draw on top.
            learn.transform.SetAsLastSibling();

            var controller = new GameObject("UITestLiveSign").AddComponent<UITestLiveSignController>();
            Assign(controller, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(controller, "learn", learn.GetComponent<LearnSignScreen>());
            Assign(controller, "practice", practice.GetComponent<PracticeScreen>());
            Assign(controller, "encounter", encounter.GetComponent<EncounterScreen>());
            Assign(controller, "dialogue", dialogue.GetComponent<DialogueScreen>());
            Assign(controller, "shrine", shrine.GetComponent<ShrineScreen>());
            Assign(controller, "warning", warning.GetComponent<DungeonWarningScreen>());
            Assign(controller, "library", library);
            Assign(controller, "help", BuildHelp(hudCanvas));
            Assign(controller, "debugPanel", BuildDebugPanel(uiRoot.transform.Find("ToastCanvas")));

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[UI] Scene written to " + ScenePath);
        }

        private static GameObject BuildHelp(Transform hudCanvas)
        {
            var panel = New("TestHelp", hudCanvas);
            Center(Rect(panel), 600f, 230f);
            Rounded(panel, ThemeToken.NightPanel, 10f).raycastTarget = false;
            var text = Text(panel.transform, "Text",
                "<b>UITEST LIVE SIGN</b>  (F1 ẩn/hiện · webcam thật)\n" +
                "L · bài học (B rồi HELLO)     P · trạm luyện B, HELLO, L, YES\n" +
                "E · đánh quái (chữ Y)     D · hội thoại YES / NO / HELP (HELP: phím 3)\n" +
                "S · Đền THANK-YOU / GOODBYE     W · cảnh báo hầm đỏ (YES ×2)\n" +
                "C · camera HUD (nhận diện tự do)     R · thử lại     F2 · bảng debug\n" +
                "Esc · đóng popup     1 / 2 / 3 · chọn bằng phím như cũ",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, 16f, 12f, 16f, 12f);
            panel.SetActive(false);
            return panel;
        }

        // On the toast canvas so it stays above full-screen popups.
        private static GameObject BuildDebugPanel(Transform canvas)
        {
            var panel = New("DebugPanel", canvas);
            // Bottom-left, above the HUD menu buttons and below the lesson / practice video column.
            var rt = Rect(panel);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = Px(12f, 100f);
            rt.sizeDelta = Px(270f, 190f);
            Rounded(panel, ThemeToken.NightPanel, 8f, 0.85f).raycastTarget = false;
            var text = Text(panel.transform, "Text", "SIGN INPUT", 10f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.richText = true;
            Stretch(text.rectTransform, 8f, 6f, 8f, 6f);
            var debug = panel.AddComponent<SignInputDebugPanel>();
            Assign(debug, "text", text);
            return panel;
        }
    }
}
