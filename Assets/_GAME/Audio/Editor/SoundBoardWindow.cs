using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace SignQuest.Audio.Editor
{
    /// <summary>
    /// Tools > SignQuest > Sound Board: every key the game plays, by group, with its clips. Drop AudioClips on a row
    /// (several at once = random pick), ▶ to listen, red rows have no clip yet. Edits apply at once, also in Play mode.
    /// </summary>
    public sealed class SoundBoardWindow : EditorWindow
    {
        private static readonly Color MissingTint = new Color(1f, 0.25f, 0.2f, 0.18f);

        private SoundLibrary _lib;
        private Vector2 _scroll;
        private bool _onlyMissing;
        private bool _onlyPriority;
        private readonly Dictionary<string, bool> _open = new Dictionary<string, bool>();

        [MenuItem("Tools/SignQuest/Sound Board")]
        public static void Open() => GetWindow<SoundBoardWindow>("Sound Board").Show();

        private void OnEnable() => _lib = SoundLibraryAsset.GetOrCreate();

        private void OnDisable() => Preview.Stop();

        private void OnGUI()
        {
            if (_lib == null) _lib = SoundLibraryAsset.GetOrCreate();
            DrawToolbar();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var group in SoundKeys.All.GroupBy(k => k.Group))
                DrawGroup(group.Key, group.ToList());
            EditorGUILayout.EndScrollView();
        }

        private bool Missing(SoundKeyInfo info)
        {
            var e = _lib.Find(info.Key);
            return e == null || !e.HasClip;
        }

        private void DrawToolbar()
        {
            int missing = SoundKeys.All.Count(Missing);
            int missingStar = SoundKeys.All.Count(k => k.Priority && Missing(k));
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label($"Thiếu: {missing}/{SoundKeys.All.Count}   (★ thiếu: {missingStar})", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                _onlyMissing = GUILayout.Toggle(_onlyMissing, "Chỉ key thiếu", EditorStyles.toolbarButton);
                _onlyPriority = GUILayout.Toggle(_onlyPriority, "Chỉ ★", EditorStyles.toolbarButton);
                if (GUILayout.Button("Điền sẵn từ Epic Toon FX", EditorStyles.toolbarButton))
                {
                    Undo.RecordObject(_lib, "Prefill sounds");
                    int n = EtfxPrefill.Fill(_lib);
                    ShowNotification(new GUIContent(n > 0 ? $"Đã điền {n} key" : "Không còn key nào để điền"));
                }
                if (GUILayout.Button("Chọn asset", EditorStyles.toolbarButton)) Selection.activeObject = _lib;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                float music = EditorGUILayout.Slider("Âm lượng nhạc", _lib.MusicVolume, 0f, 1f);
                float sfx = EditorGUILayout.Slider("Âm lượng SFX", _lib.SfxVolume, 0f, 1f);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(_lib, "Sound volume");
                    _lib.MusicVolume = music;
                    _lib.SfxVolume = sfx;
                    EditorUtility.SetDirty(_lib);
                }
            }
            EditorGUILayout.HelpBox("Kéo AudioClip từ Project thả vào một dòng. Thả nhiều clip = mỗi lần phát chọn ngẫu nhiên. " +
                                    "Dòng đỏ = chưa có tiếng, game sẽ im lặng ở đó.", MessageType.None);
        }

        private void DrawGroup(string group, List<SoundKeyInfo> keys)
        {
            var shown = keys.Where(k => (!_onlyMissing || Missing(k)) && (!_onlyPriority || k.Priority)).ToList();
            if (shown.Count == 0) return;
            if (!_open.TryGetValue(group, out bool open)) open = true;
            int missing = keys.Count(Missing);
            _open[group] = open = EditorGUILayout.Foldout(open, $"{group}   ({keys.Count - missing}/{keys.Count})", true, EditorStyles.foldoutHeader);
            if (!open) return;
            foreach (var info in shown) DrawRow(info);
            EditorGUILayout.Space(4);
        }

        private void DrawRow(SoundKeyInfo info)
        {
            var entry = _lib.Find(info.Key);
            var row = EditorGUILayout.BeginHorizontal();
            if (entry == null || !entry.HasClip) EditorGUI.DrawRect(row, MissingTint);

            GUILayout.Label(info.Priority ? "★" : "", GUILayout.Width(14));
            GUILayout.Label(new GUIContent(info.Key, info.Description), EditorStyles.boldLabel, GUILayout.Width(170));
            GUILayout.Label(info.Description, GUILayout.Width(220));

            using (new EditorGUILayout.VerticalScope(GUILayout.Width(200)))
            {
                if (entry != null)
                {
                    for (int i = 0; i < entry.Clips.Count; i++)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            EditorGUI.BeginChangeCheck();
                            var clip = (AudioClip)EditorGUILayout.ObjectField(entry.Clips[i], typeof(AudioClip), false);
                            if (EditorGUI.EndChangeCheck()) Edit("Change clip", () => entry.Clips[i] = clip);
                            if (GUILayout.Button("×", GUILayout.Width(20)))
                            {
                                int at = i;
                                Edit("Remove clip", () => entry.Clips.RemoveAt(at));
                                GUIUtility.ExitGUI();
                            }
                        }
                    }
                }
                var drop = GUILayoutUtility.GetRect(180, 20);
                GUI.Box(drop, "＋ thả clip vào đây", EditorStyles.helpBox);
                HandleDrop(drop, info.Key);
            }

            using (new EditorGUI.DisabledScope(entry == null || !entry.HasClip))
            {
                if (GUILayout.Button("▶", GUILayout.Width(26))) Preview.Play(entry);
            }
            if (entry != null)
            {
                EditorGUI.BeginChangeCheck();
                float volume = GUILayout.HorizontalSlider(entry.Volume, 0f, 1f, GUILayout.Width(90));
                GUILayout.Label(Mathf.RoundToInt(volume * 100) + "%", GUILayout.Width(36));
                if (EditorGUI.EndChangeCheck()) Edit("Sound volume", () => entry.Volume = volume);
            }
            EditorGUILayout.EndHorizontal();
            HandleDrop(row, info.Key);
        }

        private void HandleDrop(Rect area, string key)
        {
            var e = Event.current;
            if ((e.type != EventType.DragUpdated && e.type != EventType.DragPerform) || !area.Contains(e.mousePosition)) return;
            var clips = DragAndDrop.objectReferences.OfType<AudioClip>().ToList();
            if (clips.Count == 0) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (e.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                Edit("Add clips", () =>
                {
                    var entry = _lib.GetOrAdd(key);
                    entry.Clips.RemoveAll(c => c == null);
                    foreach (var c in clips)
                        if (!entry.Clips.Contains(c)) entry.Clips.Add(c);
                });
            }
            e.Use();
        }

        private void Edit(string undo, Action change)
        {
            Undo.RecordObject(_lib, undo);
            change();
            EditorUtility.SetDirty(_lib);
            Repaint();
        }

        /// <summary>Plays a clip in the Editor, also outside Play mode (UnityEditor.AudioUtil, internal).</summary>
        private static class Preview
        {
            private static readonly Type AudioUtil = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");

            public static void Play(SoundEntry entry)
            {
                if (entry == null || AudioUtil == null) return;
                var clips = entry.Clips.Where(c => c != null).ToList();
                if (clips.Count == 0) return;
                Stop();
                var play = AudioUtil.GetMethod("PlayPreviewClip", BindingFlags.Static | BindingFlags.Public,
                    null, new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null);
                play?.Invoke(null, new object[] { clips[UnityEngine.Random.Range(0, clips.Count)], 0, false });
            }

            public static void Stop()
            {
                AudioUtil?.GetMethod("StopAllPreviewClips", BindingFlags.Static | BindingFlags.Public)?.Invoke(null, null);
            }
        }
    }
}
