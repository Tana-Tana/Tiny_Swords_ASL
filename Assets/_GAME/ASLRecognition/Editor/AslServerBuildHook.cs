using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AslRecognition.Editor
{
    /// <summary>Copies the PyInstaller bundle (ASLServer~/dist/asl_server) into the player's
    /// StreamingAssets/ASLServer. Kept out of Assets/ so Unity never imports ~1 GB of files.</summary>
    public sealed class AslServerBuildHook : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private const string TargetFolder = "ASLServer";

        public int callbackOrder => 0;

        private static string SourceDir =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ASLServer~", "dist", "asl_server"));

        private static bool IsWindows(BuildTarget target) =>
            target == BuildTarget.StandaloneWindows64 || target == BuildTarget.StandaloneWindows;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!IsWindows(report.summary.platform)) return;
            if (!File.Exists(Path.Combine(SourceDir, "asl_server.exe")))
                throw new BuildFailedException(
                    $"ASL server bundle not found at {SourceDir}. Run ASLServer~/build.ps1 first.");
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (!IsWindows(report.summary.platform)) return;
            string exePath = report.summary.outputPath;
            string dataDir = Path.Combine(Path.GetDirectoryName(exePath),
                Path.GetFileNameWithoutExtension(exePath) + "_Data");
            string target = Path.Combine(dataDir, "StreamingAssets", TargetFolder);

            if (Directory.Exists(target)) Directory.Delete(target, true);
            CopyDirectory(SourceDir, target);
            Debug.Log($"[ASL] Copied server bundle to {target}");
        }

        private static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (var file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
            foreach (var dir in Directory.GetDirectories(source))
                CopyDirectory(dir, Path.Combine(destination, Path.GetFileName(dir)));
        }
    }
}
