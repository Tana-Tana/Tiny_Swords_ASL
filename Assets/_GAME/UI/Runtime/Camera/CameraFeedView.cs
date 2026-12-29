using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// Shows the shared camera picture of <see cref="CameraFeedService"/> at this view's size (cropped to fill,
    /// like CSS object-fit: cover) with the hand overlay on top. Each screen places and sizes its own instance.
    /// </summary>
    public sealed class CameraFeedView : MonoBehaviour
    {
        [SerializeField] private RawImage feed;
        [SerializeField] private HandLandmarkOverlay overlay;
        [Tooltip("Shown instead of the picture when there is no frame or recognition is not running.")]
        [SerializeField] private GameObject statusGroup;
        [SerializeField] private TMP_Text statusText;
        [Tooltip("Shown with the status when the source can retry (recognizer failed, webcam busy).")]
        [SerializeField] private Button retryButton;
        [SerializeField] private bool showLandmarks = true;

        private int _landmarkVersion = -1;

        public bool ShowLandmarks
        {
            get => showLandmarks;
            set
            {
                showLandmarks = value;
                _landmarkVersion = -1;
            }
        }

        /// <summary>The source of the service, or null when there is no service.</summary>
        public ICameraFeedSource Source => CameraFeedService.Instance != null ? CameraFeedService.Instance.Source : null;

        private void Awake()
        {
            if (retryButton != null) retryButton.onClick.AddListener(() => Source?.Retry());
        }

        private void OnEnable() => _landmarkVersion = -1;

        private void LateUpdate()
        {
            var source = Source;
            bool hasFrame = source != null && source.HasFrame;

            feed.enabled = hasFrame;
            if (hasFrame)
            {
                var texture = source.Texture;
                if (feed.texture != texture) feed.texture = texture;
                CameraFeedLayout.Cover((float)texture.width / texture.height, feed.rectTransform.rect.size,
                    source.UvRect, out var uv, out var window);
                feed.uvRect = uv;
                if (overlay != null) overlay.SetWindow(window);
            }

            if (overlay != null)
            {
                bool drawHands = showLandmarks && hasFrame;
                if (overlay.enabled != drawHands) overlay.enabled = drawHands;
                if (!drawHands) _landmarkVersion = -1;
                else if (source.LandmarkVersion != _landmarkVersion)
                {
                    _landmarkVersion = source.LandmarkVersion;
                    overlay.SetHands(source.Hands);
                }
            }

            string status = source == null ? "Chưa có CameraFeedService"
                : !hasFrame && source.State == CameraFeedState.Live ? "Đang bật camera…"
                : source.StatusMessage;
            bool showStatus = !string.IsNullOrEmpty(status);
            if (statusGroup != null && statusGroup.activeSelf != showStatus) statusGroup.SetActive(showStatus);
            if (statusText != null && showStatus && statusText.text != status) statusText.text = status;
            bool canRetry = showStatus && source != null && source.CanRetry;
            if (retryButton != null && retryButton.gameObject.activeSelf != canRetry) retryButton.gameObject.SetActive(canRetry);
        }
    }
}
