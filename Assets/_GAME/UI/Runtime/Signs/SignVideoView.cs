using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace SignQuest.UI
{
    /// <summary>
    /// Sample video of a sign with 0,5× / 1× / Mirror / Góc 45° buttons (UI_LAYOUT_SPEC §2). VideoPlayer →
    /// RenderTexture → RawImage; mirroring flips the RawImage uvRect. The player runs on its own clock, so the 0.25
    /// time scale of Sign Stance does not slow it down. Without a clip the box says so and the buttons are off.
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
        [SerializeField] private Button mirrorButton;
        [SerializeField] private GameObject mirrorOn;
        [SerializeField] private Button angleButton;
        [SerializeField] private GameObject angleOn;
        [Tooltip("Learners copy the sample like a mirror image, so mirroring starts on.")]
        [SerializeField] private bool mirror = true;
        [SerializeField] private bool halfSpeed = true;

        private VideoPlayer _player;
        private RenderTexture _texture;
        private VideoClip _front;
        private VideoClip _angle;
        private string _glyph;
        private bool _useAngle;
        private bool _playing;

        public bool Mirror => mirror;
        public bool HalfSpeed => halfSpeed;
        public bool UsingAngle => _useAngle && _angle != null;

        private void Awake()
        {
            _player = GetComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.isLooping = true;
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.audioOutputMode = VideoAudioOutputMode.None;
            _player.timeReference = VideoTimeReference.Freerun;
            _player.skipOnDrop = true;
            halfSpeedButton.onClick.AddListener(() => SetHalfSpeed(true));
            normalSpeedButton.onClick.AddListener(() => SetHalfSpeed(false));
            mirrorButton.onClick.AddListener(() => SetMirror(!mirror));
            angleButton.onClick.AddListener(() => SetAngle(!_useAngle));
            // Play may have been asked for while the popup was still inactive.
            if (_playing) Play();
            else Apply();
        }

        private void OnDestroy()
        {
            if (_texture == null) return;
            _texture.Release();
            Destroy(_texture);
        }

        /// <summary>Sets the clips of a sign. Keeps playing when they did not change.</summary>
        public void SetClips(string glyph, VideoClip front, VideoClip angle)
        {
            _glyph = glyph;
            if (front == _front && angle == _angle) return;
            _front = front;
            _angle = angle;
            _useAngle = false;
            if (_playing) Play();
            else Apply();
        }

        public void Play()
        {
            _playing = true;
            if (_player == null) return; // Awake not run yet: Apply there.
            var clip = UsingAngle ? _angle : _front;
            if (clip == null)
            {
                _player.Stop();
                Apply();
                return;
            }
            EnsureTexture(clip);
            if (_player.clip != clip) _player.clip = clip;
            _player.playbackSpeed = halfSpeed ? 0.5f : 1f;
            _player.Play();
            Apply();
        }

        public void Stop()
        {
            _playing = false;
            if (_player != null) _player.Stop();
        }

        public void SetHalfSpeed(bool value)
        {
            halfSpeed = value;
            if (_player != null) _player.playbackSpeed = halfSpeed ? 0.5f : 1f;
            Apply();
        }

        public void SetMirror(bool value)
        {
            mirror = value;
            Apply();
        }

        public void SetAngle(bool value)
        {
            _useAngle = value && _angle != null;
            if (_playing) Play();
            else Apply();
        }

        private void EnsureTexture(VideoClip clip)
        {
            int width = (int)clip.width, height = (int)clip.height;
            if (_texture != null && _texture.width == width && _texture.height == height) return;
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
            }
            _texture = new RenderTexture(width, height, 0) { name = "SignVideo" };
            if (aspect != null && height > 0) aspect.aspectRatio = (float)width / height;
            _player.targetTexture = _texture;
            screen.texture = _texture;
        }

        private void Apply()
        {
            bool hasClip = _front != null;
            screen.enabled = hasClip && _texture != null;
            screen.uvRect = mirror ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);
            placeholder.SetActive(!hasClip);
            if (!hasClip) placeholderText.text = $"Chưa có video mẫu {_glyph}";
            halfSpeedButton.interactable = normalSpeedButton.interactable = mirrorButton.interactable = hasClip;
            angleButton.interactable = hasClip && _angle != null;
            halfSpeedOn.SetActive(hasClip && halfSpeed);
            normalSpeedOn.SetActive(hasClip && !halfSpeed);
            mirrorOn.SetActive(hasClip && mirror);
            angleOn.SetActive(UsingAngle);
        }
    }
}
