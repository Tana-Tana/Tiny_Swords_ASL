using AslRecognition;
using UnityEditor;
using UnityEngine;
using static SignQuest.UI.Editor.UIBuilder;

namespace SignQuest.UI.Editor
{
    /// <summary>
    /// The SignInput prefab: the headless recognizer for the game (no UI of its own). One root with
    /// <see cref="AslRecognizer"/> (starts paused: webcam off until a popup or the HUD camera needs it),
    /// <see cref="CameraFeedService"/> in Recognizer mode and <see cref="SignInputService"/>. The console logger is
    /// added disabled, to turn on while play testing.
    /// </summary>
    public static class SignInputBuilder
    {
        public const string PrefabPath = UIAssetSetup.Root + "/Prefabs/SignInput.prefab";
        public const string SettingsPath = "Assets/_GAME/ASLRecognition/Settings/AslSettings.asset";

        [MenuItem("Tools/SignQuest/UI/Build SignInput Prefab")]
        public static GameObject Build()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AslSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError($"[UI] {SettingsPath} not found");
                return null;
            }

            var root = new GameObject("SignInput");
            var recognizer = root.AddComponent<AslRecognizer>();
            Assign(recognizer, "settings", settings);
            SetEnum(recognizer, "initialMode", (int)AslMode.Words);
            SetBool(recognizer, "autoStart", true);
            SetBool(recognizer, "startPaused", true);

            var service = root.AddComponent<CameraFeedService>();
            SetEnum(service, "mode", (int)CameraFeedMode.Recognizer);
            Assign(service, "recognizer", recognizer);

            var input = root.AddComponent<SignInputService>();
            Assign(input, "feed", service);

            var logger = root.AddComponent<AslSignConsoleLogger>();
            Assign(logger, "recognizer", recognizer);
            logger.enabled = false;

            return SavePrefab(root, PrefabPath);
        }
    }
}
