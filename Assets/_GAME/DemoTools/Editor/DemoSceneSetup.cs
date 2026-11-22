using System.Linq;
using SignQuest.Game.Editor;
using SignQuest.UI;
using SignQuest.UI.Editor;
using UnityEditor;
using UnityEngine;
using static SignQuest.UI.Editor.UIBuilder;

namespace SignQuest.Game.DemoTools.Editor
{
    /// <summary>
    /// Adds the <see cref="DemoDirector"/> to Game.unity every time <c>Tools/SignQuest/Build Game Scene</c> runs: the
    /// demo keys panel under the F1 help, the status line in the debug panel, and the scene presets.
    /// </summary>
    [InitializeOnLoad]
    public static class DemoSceneSetup
    {
        public const string PresetsFolder = "Assets/_GAME/DemoTools/Presets";

        static DemoSceneSetup()
        {
            GameSceneBuilder.SceneBuilt -= AddDirector;
            GameSceneBuilder.SceneBuilt += AddDirector;
        }

        private static void AddDirector(GameSceneParts parts)
        {
            var go = new GameObject("DemoDirector");
            var director = go.AddComponent<DemoDirector>();
            Assign(director, "game", parts.Game);
            Assign(director, "keysPanel", BuildKeys(parts.HudCanvas));
            Assign(director, "debugPanel", parts.DebugPanel);
            Assign(director, "status", BuildStatus(parts.DebugPanel));
            AssignPresets(director);
            Debug.Log("[Demo] DemoDirector added to the Game scene (untick it to turn the demo keys off)");
        }

        /// <summary>Puts Presets/C{n}_*.asset into the director's scene slots; missing ones stay empty (warning).</summary>
        public static void AssignPresets(DemoDirector director)
        {
            var so = new SerializedObject(director);
            var list = so.FindProperty("scenes");
            list.arraySize = DemoDirector.SceneCount;
            for (int n = 1; n <= DemoDirector.SceneCount; n++)
            {
                var preset = FindPreset(n);
                if (preset == null) Debug.LogWarning($"[Demo] No preset for scene {n} ({PresetsFolder}/C{n}_*.asset): run Tools/SignQuest/Demo/Build Presets");
                list.GetArrayElementAtIndex(n - 1).objectReferenceValue = preset;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The preset of scene <paramref name="scene"/>: Presets/C{scene}_*.asset (first by name), or null.</summary>
        public static SavePreset FindPreset(int scene)
        {
            if (!AssetDatabase.IsValidFolder(PresetsFolder)) return null;
            return AssetDatabase.FindAssets("t:SavePreset", new[] { PresetsFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => System.IO.Path.GetFileName(p).StartsWith($"C{scene}_"))
                .OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<SavePreset>)
                .FirstOrDefault();
        }

        /// <summary>Under the F1 help panel (600 × 220, centred), same look.</summary>
        private static GameObject BuildKeys(Transform hudCanvas)
        {
            var panel = New("DemoKeys", hudCanvas);
            Center(Rect(panel), 600f, 84f, 0f, 160f);
            Rounded(panel, ThemeToken.NightPanel, 10f).raycastTarget = false;
            var text = Text(panel.transform, "Text",
                "<b>DEMO</b>  (F1 ẩn/hiện)\n" +
                "Ctrl+1…9 · nhảy tới cảnh 1–9     F5 · ép ký ĐÚNG     F6 · ép ký SAI\n" +
                "F7 · login mới (sang ngày)     F8 · mở thư mục log     F2 · bảng debug",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, 16f, 10f, 16f, 10f);
            panel.SetActive(false);
            return panel;
        }

        /// <summary>A two-line status (Pim, height level, fps) at the bottom of the debug panel, which grows to fit.</summary>
        private static TMPro.TMP_Text BuildStatus(GameObject debugPanel)
        {
            const float lines = 34f;
            var rt = Rect(debugPanel);
            rt.sizeDelta += Px(0f, lines);
            var old = debugPanel.transform.Find("Text") as RectTransform;
            if (old != null) old.offsetMin += Px(0f, lines);
            var status = Text(debugPanel.transform, "DemoStatus", "", 10f, ThemeFont.Body, 400, ThemeToken.Parchment);
            status.richText = true;
            var s = status.rectTransform;
            s.anchorMin = new Vector2(0f, 0f);
            s.anchorMax = new Vector2(1f, 0f);
            s.pivot = new Vector2(0.5f, 0f);
            s.offsetMin = Px(8f, 4f);
            s.offsetMax = Px(-8f, 4f + lines);
            return status;
        }
    }
}
