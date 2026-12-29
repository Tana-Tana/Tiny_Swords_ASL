using AslRecognition;
using UnityEngine;

namespace SignQuest.UI
{
    public enum CameraFeedMode
    {
        /// <summary>The game: picture and landmarks from <see cref="AslRecognizer"/>.</summary>
        Recognizer,
        /// <summary>UI test scenes: generated picture and hand, no webcam.</summary>
        Fake,
    }

    /// <summary>
    /// The only owner of the camera picture shown in the UI (UI_LAYOUT_SPEC §2.1). Every
    /// <see cref="CameraFeedView"/> reads from here; no screen opens a camera. In this project Unity already
    /// holds the webcam inside <see cref="AslRecognizer"/>, so the service wraps it instead of opening another one.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class CameraFeedService : MonoBehaviour
    {
        public static CameraFeedService Instance { get; private set; }

        [SerializeField] private CameraFeedMode mode = CameraFeedMode.Recognizer;
        [Tooltip("Recognizer mode: found in the scene when empty.")]
        [SerializeField] private AslRecognizer recognizer;

        public CameraFeedMode Mode => mode;
        /// <summary>Recognizer mode: the recognizer the picture comes from (null in Fake mode or before Awake).</summary>
        public AslRecognizer Recognizer => mode == CameraFeedMode.Recognizer ? recognizer : null;
        public ICameraFeedSource Source { get; private set; }
        /// <summary>The fake source in Fake mode (to switch states in test scenes), otherwise null.</summary>
        public FakeFeedSource Fake => Source as FakeFeedSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[UI] Second CameraFeedService on '{name}', disabled. Keep exactly one.", this);
                enabled = false;
                return;
            }
            Instance = this;

            if (mode == CameraFeedMode.Fake)
            {
                Source = new FakeFeedSource();
                return;
            }
            if (recognizer == null) recognizer = FindAnyObjectByType<AslRecognizer>(FindObjectsInactive.Include);
            if (recognizer == null) Debug.LogError("[UI] CameraFeedService: no AslRecognizer in the scene", this);
            Source = new RecognizerFeedSource(recognizer);
        }

        private void Update() => Source?.Tick(Time.unscaledTime);

        private void OnDestroy()
        {
            if (Instance != this) return;
            Source?.Dispose();
            Source = null;
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode() => Instance = null;
    }
}
