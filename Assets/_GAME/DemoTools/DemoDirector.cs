using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using SignQuest.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.Game.DemoTools
{
    /// <summary>
    /// The stage tools of the thesis demo (spec §11): Ctrl+1…9 jump to a scene's preset, F5 / F6 force a right / wrong
    /// sign, F7 starts a new play day, F8 opens the log folder, F1 shows the demo keys, F2 the debug panel. Seeds the
    /// sign queue per spot. Untick the component to turn it all off; players built without SIGNQUEST_DEMO turn it off
    /// themselves. The game never references this class.
    /// </summary>
    public sealed class DemoDirector : MonoBehaviour
    {
        public const int SceneCount = 9;

        [SerializeField] private Game game;
        [Tooltip("Preset của cảnh 1…9 (Ctrl+1…9)")]
        [SerializeField] private SavePreset[] scenes = new SavePreset[SceneCount];
        [Tooltip("Ép ký hiệu theo điểm: mọi lượt hỏi của điểm đó ra ký hiệu này")]
        [SerializeField] private List<ForcedSign> forcedSigns = new List<ForcedSign>
        {
            new ForcedSign { SpotId = "defeat:goblin-1", Glyph = "B" },
            new ForcedSign { SpotId = "defeat:goblin-2", Glyph = "O" },
            new ForcedSign { SpotId = "open:ruong-chu", Glyph = "L" },
        };
        [Tooltip("Sau khi nhảy cảnh, game lưu vào file này (save thật không bị đè)")]
        [SerializeField] private string presetSaveFile = DemoSaveFile.Default;
        [SerializeField] private GameObject keysPanel;
        [SerializeField] private GameObject debugPanel;
        [SerializeField] private TMP_Text status;
        [Tooltip("Ghi fps vào log mỗi bấy nhiêu giây (đo trên bản build)")]
        [SerializeField] private float fpsLogSeconds = 10f;

        private FpsMeter _fps;
        private float _nextStatusAt;

        public Game Game => game;
        public IReadOnlyList<SavePreset> Scenes => scenes;

        private void OnEnable()
        {
#if !UNITY_EDITOR && !SIGNQUEST_DEMO
            enabled = false;
            return;
#else
            // OnEnable of a freshly loaded scene runs before any Start, so Game.Start sees the override. A jump has
            // already filled Next (progress, save file): keep that, add the seeded queue.
            Game.Next ??= new GameStart();
            Game.Next.QueueOverride = new DemoQueueOverride(forcedSigns);
            _fps = new FpsMeter(fpsLogSeconds);
#endif
        }

        /// <summary>EditorPrefs key: the scene the editor menu Tools/SignQuest/Play/Demo Scene asked to start from.</summary>
        public const string PlaySceneKey = "SignQuest.Demo.PlayScene";

        private void Start()
        {
            if (keysPanel != null) keysPanel.SetActive(false);
            if (debugPanel != null) debugPanel.SetActive(false);
            if (game != null) StartCoroutine(ToastStartLabel());
#if UNITY_EDITOR
            int scene = UnityEditor.EditorPrefs.GetInt(PlaySceneKey, 0);
            if (scene > 0)
            {
                UnityEditor.EditorPrefs.DeleteKey(PlaySceneKey);
                StartCoroutine(JumpWhenReady(scene));
            }
#endif
        }

        // The jump needs the world (map, content) loaded: Game.Restart refuses until Pim exists.
        private IEnumerator JumpWhenReady(int scene)
        {
            float until = Time.realtimeSinceStartup + 30f;
            while ((game == null || game.Context == null || game.Player == null) && Time.realtimeSinceStartup < until) yield return null;
            yield return new WaitForSecondsRealtime(0.3f);
            JumpToScene(scene);
        }

        // Read after the wait, not in Start: Game.Start (which reads the jump's label) may run after this Start.
        private IEnumerator ToastStartLabel()
        {
            yield return new WaitForSecondsRealtime(1f); // once the HUD is up
            if (game != null && !string.IsNullOrEmpty(game.StartLabel)) Toast.Show(game.StartLabel);
        }

        private void Update()
        {
            if (game == null || game.Context == null) return;
            var keyboard = Keyboard.current;
            if (keyboard != null) ReadKeys(keyboard);
            if (_fps != null && _fps.Add(Time.unscaledDeltaTime))
            {
                var input = game.Context.Input;
                Debug.Log($"[Demo] fps game {_fps.Average:0.0} (min {_fps.Min:0.0}) · camera {input.Live?.Fps ?? 0} · " +
                          $"waiting {input.Owner?.GetType().Name ?? "none"}");
            }
            if (debugPanel != null && debugPanel.activeSelf && status != null && Time.unscaledTime >= _nextStatusAt)
            {
                _nextStatusAt = Time.unscaledTime + 0.5f;
                status.text = StatusText();
            }
        }

        private void ReadKeys(Keyboard keyboard)
        {
            if (keyboard.ctrlKey.isPressed)
            {
                var digits = new[]
                {
                    keyboard.digit1Key, keyboard.digit2Key, keyboard.digit3Key, keyboard.digit4Key, keyboard.digit5Key,
                    keyboard.digit6Key, keyboard.digit7Key, keyboard.digit8Key, keyboard.digit9Key,
                };
                for (int i = 0; i < digits.Length; i++)
                {
                    if (!digits[i].wasPressedThisFrame) continue;
                    JumpToScene(i + 1);
                    return;
                }
            }
            if (keyboard.f5Key.wasPressedThisFrame) ForceAttempt(true);
            if (keyboard.f6Key.wasPressedThisFrame) ForceAttempt(false);
            if (keyboard.f7Key.wasPressedThisFrame) NewDay();
            if (keyboard.f8Key.wasPressedThisFrame) OpenLogFolder();
            if (keyboard.f1Key.wasPressedThisFrame && keysPanel != null) keysPanel.SetActive(!keysPanel.activeSelf);
            if (keyboard.f2Key.wasPressedThisFrame && debugPanel != null) debugPanel.SetActive(!debugPanel.activeSelf);
        }

        // ---- actions (also the Inspector buttons) ----

        /// <summary>Restarts the game from scene <paramref name="scene"/>'s preset (1…9).</summary>
        public void JumpToScene(int scene)
        {
            var preset = scene >= 1 && scene <= scenes.Length ? scenes[scene - 1] : null;
            if (preset == null || game == null || game.Context == null)
            {
                Toast.Show($"Chưa có preset cho cảnh {scene}");
                return;
            }
            var warnings = new List<string>();
            var data = preset.Flatten(warnings);
            var save = PresetSave.ToSaveData(data, game.Context.Catalog, warnings);
            foreach (var w in warnings) Debug.LogWarning(w, preset);
            string saveFile = DemoSaveFile.Resolve(presetSaveFile, out bool replaced);
            if (replaced) Debug.LogWarning($"[Demo] presetSaveFile \"{presetSaveFile}\" would overwrite the real save: using {saveFile}", this);
            bool started = game.Restart(new GameStart
            {
                Progress = save,
                HasPosition = data.HasPosition,
                Position = data.Position,
                Level = data.ElevationLevel,
                SaveFile = saveFile,
                Label = $"Cảnh {scene} · {data.Title}",
            });
            if (started) Debug.Log($"[Demo] Jump to scene {scene}: {preset.name} ({data.QuestId}/{data.QuestStep}, {save.Signs.Count} signs)");
            else Toast.Show("Đang nạp cảnh, thử lại sau giây lát");
        }

        /// <summary>F5 / F6: a made-up right / wrong attempt on the popup waiting for a sign.</summary>
        public void ForceAttempt(bool correct)
        {
            if (game == null || game.Flows == null) return;
            if (game.Flows.TryForce(correct)) Debug.Log("[Demo] Keyboard attempt (F5/F6): " + (correct ? "right" : "wrong"));
            else Toast.Show("Không có popup nào đang chờ ký");
        }

        /// <summary>F7: "new login" — the next play day (review chests refill, old signs come due).</summary>
        public void NewDay()
        {
            if (game != null) game.NewDay();
        }

        /// <summary>F8: the folder of the save and the learning log, in the file browser.</summary>
        public void OpenLogFolder() => Application.OpenURL(new Uri(Game.DataDirectory).AbsoluteUri);

        // ---- debug ----

        private string StatusText()
        {
            var live = game.Context.Input.Live;
            var player = game.Player;
            string where = player != null ? $"Pim ({player.position.x:0.0}, {player.position.y:0.0}) · tầng {ElevationLevel()}" : "Pim: chưa có map";
            string fps = _fps != null && _fps.Average > 0f ? $"{_fps.Average:0} (min {_fps.Min:0})" : $"{1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f):0}";
            return $"{where}\nfps game {fps} · camera {live?.Fps ?? 0} · save {game.SaveFile}";
        }

        /// <summary>The map's current height level (ElevationManager lives in Assembly-CSharp, reached by name).</summary>
        private static string ElevationLevel()
        {
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (behaviour == null || behaviour.GetType().Name != "ElevationManager") continue;
                var level = behaviour.GetType().GetProperty("CurrentLevel", BindingFlags.Public | BindingFlags.Instance);
                return level?.GetValue(behaviour)?.ToString() ?? "?";
            }
            return "?";
        }
    }
}
