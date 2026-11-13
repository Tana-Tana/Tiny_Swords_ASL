using SignQuest.UI;
using TMPro;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// Where to go next: a gold arrow on a ring around Pim pointing at the next objective, with its name and
    /// distance, and a bobbing hand over the objective while it is on screen. Both hide once Pim is close (the
    /// E prompt takes over) and while a popup is open. The objective can also be a HUD element (the Sign Book
    /// button): then only the hand shows, pointing up at it.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class QuestGuide : MonoBehaviour
    {
        [SerializeField] private RectTransform arrow;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform hand;
        [Tooltip("Arrow distance from Pim, canvas units.")]
        [SerializeField] private float ringRadius = 170f;
        [Tooltip("Arrow and hand hide within this distance of the objective (world units).")]
        [SerializeField] private float arriveDistance = 2.2f;
        [Tooltip("Hand tip above a world objective (world units).")]
        [SerializeField] private float handHeight = 1.5f;
        [Tooltip("Hand bob, canvas units.")]
        [SerializeField] private float bob = 14f;

        private RectTransform _rect;
        private CanvasGroup _group;
        private Transform _player;
        private Transform _target;
        private RectTransform _uiTarget;
        private string _name;

        public RectTransform Arrow => arrow;

        public void Follow(Transform player, Transform target, string targetName)
        {
            _player = player;
            _target = target;
            _uiTarget = null;
            _name = targetName;
        }

        public void Point(RectTransform uiTarget)
        {
            _target = null;
            _uiTarget = uiTarget;
        }

        public void Clear()
        {
            _target = null;
            _uiTarget = null;
        }

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            bool arrowOn = false, handOn = false;
            if (cam != null && Visible())
            {
                if (_target != null && _player != null) PlaceWorld(cam, ref arrowOn, ref handOn);
                else if (_uiTarget != null && _uiTarget.gameObject.activeInHierarchy) handOn = PlaceHandAt(_uiTarget);
            }
            arrow.gameObject.SetActive(arrowOn);
            label.gameObject.SetActive(arrowOn);
            hand.gameObject.SetActive(handOn);
        }

        // Hidden under popups, except the coach pointing at the arrow itself.
        private static bool Visible()
        {
            var stack = UIScreenStack.Instance;
            return stack == null || !stack.HasBlockingScreen || stack.Count == 1 && stack.Top is CoachMarks;
        }

        private void PlaceWorld(Camera cam, ref bool arrowOn, ref bool handOn)
        {
            Vector2 delta = _target.position - _player.position;
            float distance = delta.magnitude;
            if (distance < arriveDistance) return;

            if (ToLocal(cam.WorldToScreenPoint(_player.position), out var pim))
            {
                var dir = delta / distance;
                // Clear of Pim's sprite, nudging outwards like the hand.
                arrow.anchoredPosition = pim + dir * (ringRadius + Bob() * 0.6f);
                arrow.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                label.rectTransform.anchoredPosition = pim + dir * ringRadius + new Vector2(0f, -48f);
                label.text = $"{_name} · {Mathf.RoundToInt(distance)} m";
                arrowOn = true;
            }

            var screen = cam.WorldToScreenPoint(_target.position + Vector3.up * handHeight);
            if (screen.z < 0f || screen.x < 0f || screen.x > Screen.width || screen.y < 0f || screen.y > Screen.height) return;
            if (!ToLocal(screen, out var tip)) return;
            // The sprite points up; flipped, its tip (pivot) points down at the objective.
            hand.localScale = new Vector3(1f, -1f, 1f);
            hand.anchoredPosition = tip + new Vector2(0f, Bob());
            handOn = true;
        }

        private bool PlaceHandAt(RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var canvas = target.GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            // From below, or from above (flipped) for elements in the lower half of the screen.
            bool fromAbove = RectTransformUtility.WorldToScreenPoint(cam, corners[0]).y < Screen.height * 0.5f;
            var edge = fromAbove ? (corners[1] + corners[2]) * 0.5f : (corners[0] + corners[3]) * 0.5f;
            if (!ToLocal(RectTransformUtility.WorldToScreenPoint(cam, edge), out var tip)) return false;
            float away = 6f + Bob();
            hand.localScale = new Vector3(1f, fromAbove ? -1f : 1f, 1f);
            hand.anchoredPosition = tip + new Vector2(0f, fromAbove ? away : -away);
            return true;
        }

        private float Bob() => (Mathf.Sin(Time.unscaledTime * 6f) * 0.5f + 0.5f) * bob;

        private bool ToLocal(Vector3 screen, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screen, null, out local);
    }
}
