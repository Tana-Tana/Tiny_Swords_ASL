using UnityEditor;
using UnityEngine;

namespace SignQuest.Game.DemoTools.Editor
{
    /// <summary>In Play mode: buttons for every demo key (the Editor may keep Ctrl+1…9 for its own window shortcuts).</summary>
    [CustomEditor(typeof(DemoDirector))]
    public sealed class DemoDirectorEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var director = (DemoDirector)target;
            EditorGUILayout.Space();
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Khi Play: nút nhảy cảnh và các phím demo hiện ở đây.", MessageType.Info);
                return;
            }
            EditorGUILayout.LabelField("Nhảy cảnh (Ctrl+1…9)", EditorStyles.boldLabel);
            for (int n = 1; n <= director.Scenes.Count; n++)
            {
                var preset = director.Scenes[n - 1];
                using (new EditorGUI.DisabledScope(preset == null || !director.isActiveAndEnabled))
                    if (GUILayout.Button($"Cảnh {n} · {(preset != null ? preset.Data.Title : "(chưa có preset)")}"))
                        director.JumpToScene(n);
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("F5 Ép đúng")) director.ForceAttempt(true);
            if (GUILayout.Button("F6 Ép sai")) director.ForceAttempt(false);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("F7 Ngày mới")) director.NewDay();
            if (GUILayout.Button("F8 Thư mục log")) director.OpenLogFolder();
            EditorGUILayout.EndHorizontal();
        }
    }
}
