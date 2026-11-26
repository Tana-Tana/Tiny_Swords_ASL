using SignQuest.Game.Editor;
using UnityEditor;

namespace SignQuest.Game.DemoTools.Editor
{
    /// <summary>
    /// Tools/SignQuest/Play/Demo Scene/1…9: Play Game.unity and jump straight to that demo preset (the Ctrl+1…9 keys,
    /// which the Editor keeps for its own windows). The preset saves to save.demo.json; save.json is not touched.
    /// </summary>
    public static class DemoPlayMenu
    {
        private const string Menu = "Tools/SignQuest/Play/Demo Scene/";

        [MenuItem(Menu + "1 · Đầu M01 (kiểm tra camera)", priority = 10)] private static void S1() => Play(1);
        [MenuItem(Menu + "2 · Sau M01", priority = 11)] private static void S2() => Play(2);
        [MenuItem(Menu + "3 · Sau M02", priority = 12)] private static void S3() => Play(3);
        [MenuItem(Menu + "4 · Sau M03", priority = 13)] private static void S4() => Play(4);
        [MenuItem(Menu + "5 · Sau M04", priority = 14)] private static void S5() => Play(5);
        [MenuItem(Menu + "6 · Trước Đền làng", priority = 15)] private static void S6() => Play(6);
        [MenuItem(Menu + "7 · Lâu đài (M07)", priority = 16)] private static void S7() => Play(7);
        [MenuItem(Menu + "8 · Trước Hầm D1 (M10)", priority = 17)] private static void S8() => Play(8);
        [MenuItem(Menu + "9 · Sau Ấn Đất · Sổ", priority = 18)] private static void S9() => Play(9);

        private static void Play(int scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorPrefs.SetInt(DemoDirector.PlaySceneKey, scene);
            SignQuestTools.PlayGameScene();
            // Cancelled (the user kept the open scene): do not jump on some later Play.
            if (!EditorApplication.isPlayingOrWillChangePlaymode) EditorPrefs.DeleteKey(DemoDirector.PlaySceneKey);
        }
    }
}
