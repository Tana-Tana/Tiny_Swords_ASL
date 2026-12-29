using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace SignQuest.UI
{
    /// <summary>
    /// Sample video of a sign with 0,5× / 1× buttons and a YouTube-style expand button (UI_LAYOUT_SPEC §2).
    /// VideoPlayer → RenderTexture → RawImage, always fitted inside its box (never cropped). The expanded view is a
    /// child with its own sorting canvas, stretched over the whole root canvas and showing the same RenderTexture,
    /// so playback simply carries on. The player runs on its own clock, so the 0.25 time scale of Sign Stance does
    /// not slow it down. Without a clip the box says so and the buttons are off.
    /// </summary>
    [RequireComponent(typeof(VideoPlayer))]
    public sealed class SignVideoView : MonoBehaviour
    {
        [SerializeField] private RawImage screen;
        [Tooltip("Keeps the clip's aspect ratio inside the box.")]
        [SerializeField] private AspectRatioFitter aspect;
        [SerializeField] private GameObject placeholder;
        [SerializeField] private TMP_Text placeholderText;
        [SerializeField] private Button halfSpeedButton;
        [SerializeField] private GameObject halfSpeedOn;
        [SerializeField] private Button normalSpeedButton;
        [SerializeField] private GameObject normalSpeedOn;
        [SerializeField] private bool halfSpeed;

        [Header("Expanded")]
        [SerializeField] private Button expandButton;
        [Tooltip("Inactive child with an override-sorting Canvas: dark backdrop, big screen, collapse button.")]
        [SerializeField] private RectTransform expandedRoot;
        [SerializeField] private RawImage expandedScreen;
        [SerializeField] private AspectRatioFitter expandedAspect;
        [SerializeField] private Button collapseButton;
        [Tooltip("The dark backdrop: clicking it collapses too.")]
        [SerializeField] private Button expandedBackdrop;
        [Tooltip("Drawn this many sorting orders above the popup's canvas.")]
        [SerializeField] private int expandedSortingOffset = 50;

        private VideoPlayer _player;
        private RenderTexture _texture;
        private VideoClip _clip;
        private string _glyph;
        private bool _playing;
        // False from a clip change until its first frame reaches the texture, so the last frame of the previous
        // sign never shows.
        private bool _hasFrame;
        private bool _expanded;

        public bool HalfSpeed => halfSpeed;
        public bool Expanded => _expanded;

        private void Awake()
        {
            _player = GetComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.isLooping = true;
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.audioOutputMode = VideoAudioOutputMode.None;
            _player.timeReference = VideoTimeReference.Freerun;
            _player.skipOnDrop = true;
            _player.frameReady += OnFrameReady;
            halfSpeedButton.onClick.AddListener(() => SetHalfSpeed(true));
            normalSpeedButton.onClick.AddListener(() => SetHalfSpeed(false));
            expandButton.onClick.AddListener(() => SetExpanded(true));
            collapseButton.onClick.AddListener(() => SetExpanded(false));
            expandedBackdrop.onClick.AddListener(() => SetExpanded(false));
            Apply();
        }

        // Play may have been asked for while the popup was still inactive, or the view was hidden while playing.
        private void OnEnable()
        {
            // Closed while expanded (OnDisable could only clear the flag): no backdrop flash on reopen.
            if (!_expanded && expandedRoot.gameObject.activeSelf) expandedRoot.gameObject.SetActive(false);
            if (_playing && _player != null) Play();
        }

        private void OnDisable()
        {
            if (_player != null) _player.Stop();
            // Hierarchy changes are not allowed while deactivating: LateUpdate hides the expanded view on return.
            _expanded = false;
        }

        private void LateUpdate()
        {
            if (expandedRoot.gameObject.activeSelf != _expanded) expandedRoot.gameObject.SetActive(_expanded);
            if (_expanded) CoverRootCanvas();
        }

        private void OnDestroy()
        {
            if (_texture == null) return;
            _texture.Release();
            Destroy(_texture);
        }

        /// <summary>Sets the clip of a sign. Keeps playing (and the chosen speed) when it did not change.</summary>
        public void SetClip(string glyph, VideoClip clip)
        {
            _glyph = glyph;
            if (clip == _clip)
            {
                Apply();
                return;
            }
            _clip = clip;
            _hasFrame = false;
            if (_playing) Play();
            else Apply();
        }

        public void Play()
        {
            _playing = true;
            if (_player == null) return; // Awake not run yet: OnEnable plays.
            if (_clip == null)
            {
                _player.Stop();
                Apply();
                return;
            }
            EnsureTexture(_clip);
            if (_player.clip != _clip)
            {
                _hasFrame = false;
                _player.clip = _clip;
                ClearTexture();
            }
            if (!_hasFrame) _player.sendFrameReadyEvents = true;
            _player.playbackSpeed = halfSpeed ? 0.5f : 1f;
            if (isActiveAndEnabled) _player.Play();
            Apply();
        }

        public void Stop()
        {
            _playing = false;
            if (_player != null) _player.Stop();
            // May run while the popup is being deactivated (UIScreen.OnDisable → OnClosed): LateUpdate hides it.
            _expanded = false;
        }

        public void SetHalfSpeed(bool value)
        {
            halfSpeed = value;
            if (_player != null) _player.playbackSpeed = halfSpeed ? 0.5f : 1f;
            Apply();
        }

        public void SetExpanded(bool value)
        {
            _expanded = value && _clip != null && isActiveAndEnabled;
            if (expandedRoot.gameObject.activeSelf == _expanded) return;
            expandedRoot.gameObject.SetActive(_expanded);
            if (!_expanded) return;
            // After SetActive: a nested canvas drops overrideSorting set while it was inactive.
            var canvas = expandedRoot.GetComponent<Canvas>();
            var parentCanvas = screen.canvas;
            canvas.overrideSorting = true;
            canvas.sortingLayerID = parentCanvas.sortingLayerID;
            canvas.sortingOrder = parentCanvas.sortingOrder + expandedSortingOffset;
            CoverRootCanvas();
        }

        public void ToggleExpanded() => SetExpanded(!_expanded);

        /// <summary>Stretches the expanded view over the root canvas, wherever this view sits in the layout.</summary>
        private void CoverRootCanvas()
        {
            var root = (RectTransform)screen.canvas.rootCanvas.transform;
            var parent = (RectTransform)expandedRoot.parent;
            expandedRoot.anchorMin = expandedRoot.anchorMax = expandedRoot.pivot = new Vector2(0.5f, 0.5f);
            expandedRoot.rotation = root.rotation;
            expandedRoot.position = root.TransformPoint(root.rect.center);
            float scale = parent.lossyScale.x > 0f ? root.lossyScale.x / parent.lossyScale.x : 1f;
            expandedRoot.sizeDelta = root.rect.size * scale;
        }

        /// <summary>The texture may be reused by the next sign: never let its last frame show again.</summary>
        private void ClearTexture()
        {
            var previous = RenderTexture.active;
            RenderTexture.active = _texture;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = previous;
        }

        private void OnFrameReady(VideoPlayer player, long frame)
        {
            player.sendFrameReadyEvents = false;
            _hasFrame = true;
            Apply();
        }

        private void EnsureTexture(VideoClip clip)
        {
            int width = (int)clip.width, height = (int)clip.height;
            float ratio = height > 0 ? (float)width / height : 16f / 9f;
            aspect.aspectRatio = expandedAspect.aspectRatio = ratio;
            if (_texture != null && _texture.width == width && _texture.height == height) return;
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
            }
            _texture = new RenderTexture(width, height, 0) { name = "SignVideo" };
            _player.targetTexture = _texture;
            screen.texture = expandedScreen.texture = _texture;
        }

        private void Apply()
        {
            bool hasClip = _clip != null;
            screen.enabled = expandedScreen.enabled = hasClip && _texture != null && _hasFrame;
            placeholder.SetActive(!hasClip);
            if (!hasClip) placeholderText.text = $"Chưa có video mẫu {_glyph}";
            halfSpeedButton.interactable = normalSpeedButton.interactable = hasClip;
            halfSpeedOn.SetActive(hasClip && halfSpeed);
            normalSpeedOn.SetActive(hasClip && !halfSpeed);
            expandButton.gameObject.SetActive(hasClip);
            if (!hasClip) _expanded = false;
        }
    }
}
