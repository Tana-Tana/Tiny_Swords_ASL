using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SignQuest.Game.DemoTools.Editor
{
    /// <summary>
    /// The demo player: Game.unity (+ the map and content it loads) with SIGNQUEST_DEMO defined, so the demo keys work.
    /// Scenes and the define are passed to this build only: Build Settings and Player Settings stay as they are.
    /// </summary>
    public static class DemoBuild
    {
        public static readonly string[] Scenes =
        {
            "Assets/_GAME/Scenes/Game.unity", "Assets/_GAME/Scenes/Map.unity", "Assets/_GAME/Scenes/Chapter01_Content.unity",
        };

        /// <summary>Next to the project folder: …/Builds/SignQuestDemo/Tiny_Swords_ASL.exe.</summary>
        public static string OutputPath =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "SignQuestDemo", "Tiny_Swords_ASL.exe"));

        [MenuItem("Tools/SignQuest/Demo/Build Demo Player (Windows)")]
        public static void Build()
        {
            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                extraScriptingDefines = new[] { "SIGNQUEST_DEMO" },
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            if (s.result == BuildResult.Succeeded)
                Debug.Log($"[Demo] Build succeeded: {OutputPath} · {s.totalSize / (1024f * 1024f):0} MB · {s.totalTime.TotalSeconds:0} s");
            else
                Debug.LogError($"[Demo] Build {s.result}: {s.totalErrors} errors (see the console above)");
        }
    }
}
