using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Demo
{
    /// <summary>
    /// HUD sign that stays over a place on the map ("TRẠM LUYỆN TẬP" over the barracks). Hidden while a popup
    /// is open or the place is off screen. Pivot at the bottom center.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class DemoWorldLabel : MonoBehaviour
    {
        [SerializeField] private Vector3 worldPosition;

        private RectTransform _rect;
        private RectTransform _parent;
        private CanvasGroup _group;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _parent = (RectTransform)_rect.parent;
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            var stack = UIScreenStack.Instance;
            bool visible = cam != null && (stack == null || !stack.HasBlockingScreen);
            var local = Vector2.zero;
            if (visible)
            {
                var screen = cam.WorldToScreenPoint(worldPosition);
                visible = screen.z >= 0f && screen.x >= 0f && screen.x <= Screen.width && screen.y >= 0f &&
                          screen.y <= Screen.height &&
                          RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, screen, null, out local);
            }
            _group.alpha = visible ? 1f : 0f;
            if (visible) _rect.anchoredPosition = local;
        }
    }
}
