using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// Everyday tools for working on the game: play from a clean start (the tutorial runs again), clear or reset save
    /// data, open the data folder, and rebuild every generated asset in the right order.
    /// </summary>
    public static class SignQuestTools
    {
        private const string Menu = "Tools/SignQuest/";

        /// <summary>Every save the game or the demo writes (the demo never touches save.json).</summary>
        public static readonly string[] SaveFiles = { Game.DefaultSaveFile, "save.demo.json" };
        public const string LearningLogFile = "learning_log.jsonl";

        // ---- Play ----

        [MenuItem(Menu + "Play/New Game (xoá save, chạy lại hướng dẫn) %#F5", priority = 0)]
        public static void PlayNewGame()
        {
            if (!EditorUtility.DisplayDialog("New Game",
                    "Xoá save (save.json, save.demo.json) rồi Play Game.unity từ đầu: kiểm tra camera và toàn bộ hướng dẫn Chương 0.\n\nLog học được giữ nguyên.",
                    "Xoá và Play", "Huỷ")) return;
            int n = DeleteSaves();
            Debug.Log($"[Tools] New game: {n} save file(s) deleted");
            PlayGameScene();
        }

        [MenuItem(Menu + "Play/Continue (Game.unity)", priority = 1)]
        public static void PlayContinue() => PlayGameScene();

        [MenuItem(Menu + "Play/New Game (xoá save, chạy lại hướng dẫn) %#F5", true)]
        [MenuItem(Menu + "Play/Continue (Game.unity)", true)]
        private static bool CanPlay() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Opens Game.unity (asking to save open changes) and enters Play mode.</summary>
        public static void PlayGameScene()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(GameSceneBuilder.ScenePath, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        // ---- Data ----

        [MenuItem(Menu + "Data/Reset Tutorial (giữ tiến trình)", priority = 20)]
        public static void ResetTutorial()
        {
            int n = 0;
            foreach (var file in SaveFiles)
            {
                string path = Path.Combine(Game.DataDirectory, file);
                if (!File.Exists(path)) continue;
                try
                {
                    var data = JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(path));
                    if (data == null) continue;
                    data.CoachSeen = new List<string>();
                    File.WriteAllText(path, JsonConvert.SerializeObject(data, Formatting.Indented));
                    n++;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[Tools] {path}: {e.Message}");
                }
            }
            Debug.Log(n > 0
                ? $"[Tools] Tutorial reset in {n} save(s): coach marks show again (the quest stays where it is)"
                : "[Tools] No save to reset: a new game always shows the tutorial");
        }

        [MenuItem(Menu + "Data/Delete Saves", priority = 21)]
        public static void DeleteSavesMenu()
        {
            if (!EditorUtility.DisplayDialog("Delete Saves", "Xoá save.json và save.demo.json? Lần Play sau bắt đầu game mới.", "Xoá", "Huỷ"))
                return;
            Debug.Log($"[Tools] {DeleteSaves()} save file(s) deleted from {Game.DataDirectory}");
        }

        [MenuItem(Menu + "Data/Delete Learning Log", priority = 22)]
        public static void DeleteLearningLog()
        {
            string path = Path.Combine(Game.DataDirectory, LearningLogFile);
            if (!File.Exists(path))
            {
                Debug.Log("[Tools] No learning log at " + path);
                return;
            }
            if (!EditorUtility.DisplayDialog("Delete Learning Log",
                    "Xoá log học (mọi lượt ký đã ghi, dùng cho số liệu đánh giá)? Không khôi phục được.", "Xoá", "Huỷ")) return;
            File.Delete(path);
            Debug.Log("[Tools] Learning log deleted: " + path);
        }

        [MenuItem(Menu + "Data/Open Data Folder", priority = 23)]
        public static void OpenDataFolder()
        {
            Directory.CreateDirectory(Game.DataDirectory);
            EditorUtility.RevealInFinder(Game.DataDirectory + Path.DirectorySeparatorChar);
        }

        [MenuItem(Menu + "Data/Delete Saves", true)]
        [MenuItem(Menu + "Data/Reset Tutorial (giữ tiến trình)", true)]
        [MenuItem(Menu + "Data/Delete Learning Log", true)]
        private static bool NotPlaying() => !EditorApplication.isPlaying;

        /// <summary>Deletes every save file; how many there were.</summary>
        public static int DeleteSaves()
        {
            int n = 0;
            foreach (var file in SaveFiles)
            {
                string path = Path.Combine(Game.DataDirectory, file);
                if (!File.Exists(path)) continue;
                File.Delete(path);
                n++;
            }
            return n;
        }

        // ---- Build ----

        /// <summary>
        /// Content scene (quests, dialogues, objects), their places on the map, Game.unity, then the content check. Run it
        /// after changing the story or the map.
        /// </summary>
        [MenuItem(Menu + "Rebuild Chapter (content → map → Game scene)", priority = 40)]
        public static void RebuildChapter()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Chapter01ContentBuilder.Build();
            Chapter01MapLayout.Run();
            GameSceneBuilder.Build();
            EditorApplication.ExecuteMenuItem("Tools/SignQuest/Demo/Build Presets");
            EditorApplication.ExecuteMenuItem("Tools/SignQuest/Validate Content");
        }
    }
}
