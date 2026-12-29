using TMPro;
using UnityEngine;
using SignQuest.Audio;

namespace SignQuest.UI
{
    /// <summary>
    /// Top-center notice ("Đã thêm vào Sổ HUNGRY “đói”") on the ToastCanvas. Messages queue up and each one
    /// hides by itself after its time (unscaled, so Sign Stance slow motion does not stretch it).
    /// Call <see cref="Show(ToastMessage)"/> from game code, on the main thread.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class Toast : MonoBehaviour
    {
        public static Toast Instance { get; private set; }

        [SerializeField] private TMP_Text text;
        [SerializeField] private TMP_Text glyph;
        [SerializeField] private TMP_Text meaning;

        private readonly ToastQueue _queue = new ToastQueue();
        private CanvasGroup _group;

        /// <summary>Queues a toast on the scene's Toast. Logs a warning when there is none.</summary>
        public static void Show(ToastMessage message)
        {
            if (Instance != null) Instance.Enqueue(message);
            else Debug.LogWarning("[UI] Toast: no Toast in the scene, dropped \"" + message?.Text + "\"");
        }

        public static void Show(string text, string glyph = null, string meaning = null) =>
            Show(new ToastMessage { Text = text, Glyph = glyph, Meaning = meaning });

        public ToastMessage Current => _queue.Current;

        public void Enqueue(ToastMessage message) => _queue.Enqueue(message);

        public void ClearAll()
        {
            _queue.Clear();
            Apply(null);
        }

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[UI] Second Toast on '{name}', disabled. Keep one per scene.", this);
                enabled = false;
                return;
            }
            Instance = this;
            Apply(null);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (_queue.Tick(now)) Apply(_queue.Current);
            _group.alpha = _queue.Alpha(now);
        }

        private void Apply(ToastMessage message)
        {
            _group.alpha = 0f;
            if (message == null) return;
            Sound.Play(SoundKeys.UiToast);
            SetPart(text, message.Text);
            SetPart(glyph, message.Glyph);
            SetPart(meaning, string.IsNullOrEmpty(message.Meaning) ? null : "“" + message.Meaning + "”");
        }

        private static void SetPart(TMP_Text label, string value)
        {
            bool show = !string.IsNullOrEmpty(value);
            label.gameObject.SetActive(show);
            if (show) label.text = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode() => Instance = null;
    }
}
