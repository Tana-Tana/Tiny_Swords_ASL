using UnityEngine;

namespace AslRecognition
{
    public enum ServerLaunchMode
    {
        /// <summary>Run the PyInstaller bundle (the only option players have).</summary>
        BundledExe,
        /// <summary>Editor only: run ASLServer~ with a local Python install.</summary>
        PythonScript,
        /// <summary>Do not start anything; connect to a server started by hand on <see cref="AslSettings.externalPort"/>.</summary>
        External
    }

    [CreateAssetMenu(menuName = "ASL/Recognizer Settings", fileName = "AslSettings")]
    public sealed class AslSettings : ScriptableObject
    {
        [Header("Server")]
        public ServerLaunchMode editorLaunchMode = ServerLaunchMode.PythonScript;
        [Tooltip("PythonScript is not available in players and falls back to BundledExe.")]
        public ServerLaunchMode playerLaunchMode = ServerLaunchMode.BundledExe;
        public string pythonExecutable = "python";
        [Tooltip("Relative to the project root.")]
        public string pythonServerDir = "ASLServer~";
        [Tooltip("BundledExe in the Editor. Relative to the project root.")]
        public string editorBundledExePath = "ASLServer~/dist/asl_server/asl_server.exe";
        [Tooltip("BundledExe in players. Relative to StreamingAssets.")]
        public string bundledExeRelativePath = "ASLServer/asl_server.exe";
        public int externalPort = 8765;
        [Tooltip("Launched servers: max wait for the ready line (cold starts can take over a minute). External: max connect time.")]
        [Min(5f)] public float startupTimeoutSec = 180f;
        [Min(1f)] public float responseTimeoutSec = 5f;

        [Header("Camera")]
        [Tooltip("Empty = first webcam.")]
        public string cameraDeviceName = "";
        public int requestedWidth = 640;
        public int requestedHeight = 480;
        public int requestedFps = 30;
        [Range(1, 30)] public int targetSendFps = 20;
        [Range(30, 100)] public int jpegQuality = 75;

        [Header("Stable sign detection")]
        public StabilizerSettings alphabet = StabilizerSettings.AlphabetDefaults();
        public StabilizerSettings words = StabilizerSettings.WordsDefaults();

        public ServerLaunchMode EffectiveLaunchMode
        {
            get
            {
                if (Application.isEditor) return editorLaunchMode;
                return playerLaunchMode == ServerLaunchMode.PythonScript ? ServerLaunchMode.BundledExe : playerLaunchMode;
            }
        }
    }
}
