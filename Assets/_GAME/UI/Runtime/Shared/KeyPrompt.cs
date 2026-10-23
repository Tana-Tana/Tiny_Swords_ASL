using TMPro;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>
    /// "E · Nói chuyện với Bà Vú" bubble floating above a world object (NPC, monster, chest). Follows the target
    /// on screen and hides while a blocking popup is open, while the target is off screen or behind the camera.
    /// The bubble's pivot (bottom center) sits <see cref="worldOffset"/> above the target.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class KeyPrompt : MonoBehaviour
    {
        [SerializeField] private TMP_Text keyLabel;
        [SerializeField] private TMP_Text actionLabel;
        [Tooltip("From the target's position to the bubble's bottom center, in world units.")]
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 0.9f, 0f);
        [Tooltip("Main camera when empty.")]
        [SerializeField] private Camera worldCamera;

        private RectTransform _rect;
        private RectTransform _parent;
        private Canvas _canvas;
        private CanvasGroup _group;
        private Transform _target;

        public Transform Target => _target;

        /// <summary>Shows the prompt above <paramref name="target"/>, e.g. ("E", "Nói chuyện với Bà Vú").</summary>
        public void Show(Transform target, string key, string action)
        {
            _target = target;
            keyLabel.text = key;
            actionLabel.text = action;
            gameObject.SetActive(true);
            Follow();
        }

        public void Hide()
        {
            _target = null;
            gameObject.SetActive(false);
        }

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _parent = (RectTransform)_rect.parent;
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            // Positioned from the parent's center, see Follow.
            _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 0.5f);
            _rect.pivot = new Vector2(0.5f, 0f);
        }

        private void LateUpdate() => Follow();

        private void Follow()
        {
            if (_rect == null) return;
            var local = Vector2.zero;
            bool visible = _target != null && TryGetLocalPoint(out local);
            var stack = UIScreenStack.Instance;
            if (stack != null && stack.HasBlockingScreen) visible = false;
            _group.alpha = visible ? 1f : 0f;
            if (visible) _rect.anchoredPosition = local;
        }

        private bool TryGetLocalPoint(out Vector2 local)
        {
            local = default;
            var cam = worldCamera != null ? worldCamera : Camera.main;
            if (cam == null) return false;
            var screen = cam.WorldToScreenPoint(_target.position + worldOffset);
            if (screen.z < 0f) return false;
            if (screen.x < 0f || screen.x > Screen.width || screen.y < 0f || screen.y > Screen.height) return false;
            var uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, screen, uiCamera, out local);
        }
    }
}
