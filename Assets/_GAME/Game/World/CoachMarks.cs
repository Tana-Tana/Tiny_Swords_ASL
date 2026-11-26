using System;
using System.Collections.Generic;
using SignQuest.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SignQuest.Game
{
    /// <summary>One coach mark: what to frame (a UI element, or nothing for a centered note) and what it is.</summary>
    public sealed class CoachStep
    {
        public Func<RectTransform> Target;
        public string Title;
        public string Text;

        public CoachStep(Func<RectTransform> target, string title, string text)
        {
            Target = target;
            Title = title;
            Text = text;
        }
    }

    /// <summary>
    /// First-time tutorial over the screen: everything dims except the framed element, a hand taps it and a paper
    /// note says what it is. Next: click, Enter, Space or the button; Esc skips the rest when <see cref="Skippable"/>. A popup on the stack, so
    /// world input, the popup under it (sign recognition, the goblin's timer) and the E prompt wait meanwhile.
    /// Steps whose target is missing or hidden are left out.
    /// </summary>
    public sealed class CoachMarks : UIScreen<IReadOnlyList<CoachStep>>, IPointerClickHandler
    {
        private const float HolePadding = 10f;
        private const float Gap = 18f;
        private const float Margin = 16f;

        [SerializeField] private RectTransform dimTop;
        [SerializeField] private RectTransform dimBottom;
        [SerializeField] private RectTransform dimLeft;
        [SerializeField] private RectTransform dimRight;
        [Tooltip("Corner brackets around the framed element: top-left, top-right, bottom-left, bottom-right.")]
        [SerializeField] private RectTransform[] corners = new RectTransform[4];
        [SerializeField] private RectTransform hand;
        [SerializeField] private RectTransform panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text text;
        [SerializeField] private TMP_Text step;
        [SerializeField] private Button next;
        [SerializeField] private TMP_Text nextLabel;
        [Tooltip("\"Esc · bỏ qua\": hidden while the tutorial cannot be skipped")]
        [SerializeField] private TMP_Text skipLabel;

        private readonly List<CoachStep> _steps = new List<CoachStep>();
        private int _index;
        private int _openedFrame = -1;
        private bool _skippable = true;

        /// <summary>Raised when the last step is done or the rest is skipped.</summary>
        public event Action Finished;

        /// <summary>Esc skips the rest (false during Chapter 0: the village tutorial cannot be skipped).</summary>
        public bool Skippable
        {
            get => _skippable;
            set
            {
                _skippable = value;
                if (skipLabel != null) skipLabel.gameObject.SetActive(value);
            }
        }

        public override void OnEscape()
        {
            if (_skippable) Hide();
        }

        protected override void Render(IReadOnlyList<CoachStep> steps)
        {
            _steps.Clear();
            foreach (var s in steps)
                if (s.Target == null || Usable(s.Target())) _steps.Add(s);
            _index = 0;
            ShowStep();
        }

        protected override void OnOpened()
        {
            _openedFrame = Time.frameCount;
            if (_steps.Count == 0) Hide();
        }

        protected override void OnClosed() => Finished?.Invoke();

        private void Awake() => next.onClick.AddListener(Next);

        public void OnPointerClick(PointerEventData eventData) => Next();

        private void Next()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            _index++;
            if (_index >= _steps.Count) Hide();
            else ShowStep();
        }

        private void ShowStep()
        {
            if (_index >= _steps.Count) return;
            var s = _steps[_index];
            title.text = s.Title;
            text.text = s.Text;
            step.text = $"{_index + 1} / {_steps.Count}";
            nextLabel.text = _index == _steps.Count - 1 ? "Đã hiểu" : "Tiếp";
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            Place();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !IsOpen) return;
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame ||
                keyboard.numpadEnterKey.wasPressedThisFrame)
                Next();
        }

        private void LateUpdate()
        {
            if (IsOpen) Place();
        }

        private static bool Usable(RectTransform target) => target != null && target.gameObject.activeInHierarchy;

        private void Place()
        {
            var root = (RectTransform)transform;
            var area = root.rect;
            var target = _index < _steps.Count ? _steps[_index].Target?.Invoke() : null;
            var hole = new Rect(area.center, Vector2.zero);
            bool framed = Usable(target) && TryGetHole(root, target, out hole);

            SetRect(dimTop, area.xMin, hole.yMax, area.xMax, area.yMax);
            SetRect(dimBottom, area.xMin, area.yMin, area.xMax, hole.yMin);
            SetRect(dimLeft, area.xMin, hole.yMin, hole.xMin, hole.yMax);
            SetRect(dimRight, hole.xMax, hole.yMin, area.xMax, hole.yMax);

            float pulse = Mathf.Sin(Time.unscaledTime * 5f) * 4f;
            var points = new[]
            {
                new Vector2(hole.xMin - pulse, hole.yMax + pulse), new Vector2(hole.xMax + pulse, hole.yMax + pulse),
                new Vector2(hole.xMin - pulse, hole.yMin - pulse), new Vector2(hole.xMax + pulse, hole.yMin - pulse),
            };
            for (int i = 0; i < corners.Length; i++)
            {
                corners[i].gameObject.SetActive(framed);
                corners[i].anchoredPosition = points[i];
            }

            // The hand comes from below and taps the frame's bottom-right corner (its tip is its pivot), or the
            // bottom-left one, mirrored, when the frame touches the right edge of the screen.
            hand.gameObject.SetActive(framed);
            float tap = (Mathf.Sin(Time.unscaledTime * 7f) * 0.5f + 0.5f) * 16f;
            bool left = hole.xMax + hand.rect.width > area.xMax;
            hand.localScale = new Vector3(left ? -1f : 1f, 1f, 1f);
            hand.anchoredPosition = left
                ? new Vector2(hole.xMin + 14f - tap, hole.yMin + 10f - tap)
                : new Vector2(hole.xMax - 14f + tap, hole.yMin + 10f - tap);

            PlacePanel(area, hole, framed);
        }

        // Below the frame, else above, else beside it; clamped on screen.
        private void PlacePanel(Rect area, Rect hole, bool framed)
        {
            var size = panel.rect.size;
            Vector2 center;
            if (!framed) center = area.center;
            else if (hole.yMin - Gap - size.y >= area.yMin + Margin)
                center = new Vector2(hole.center.x, hole.yMin - Gap - size.y * 0.5f);
            else if (hole.yMax + Gap + size.y <= area.yMax - Margin)
                center = new Vector2(hole.center.x, hole.yMax + Gap + size.y * 0.5f);
            else if (hole.xMin - Gap - size.x >= area.xMin + Margin)
                center = new Vector2(hole.xMin - Gap - size.x * 0.5f, hole.center.y);
            else
                center = new Vector2(hole.xMax + Gap + size.x * 0.5f, hole.center.y);

            float halfW = size.x * 0.5f, halfH = size.y * 0.5f;
            center.x = Mathf.Clamp(center.x, area.xMin + Margin + halfW, area.xMax - Margin - halfW);
            center.y = Mathf.Clamp(center.y, area.yMin + Margin + halfH, area.yMax - Margin - halfH);
            panel.anchoredPosition = center;
        }

        private static bool TryGetHole(RectTransform root, RectTransform target, out Rect hole)
        {
            var world = new Vector3[4];
            target.GetWorldCorners(world);
            var canvas = target.GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (var corner in world)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(cam, corner);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local))
                {
                    hole = default;
                    return false;
                }
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            var area = root.rect;
            min = Vector2.Max(min - Vector2.one * HolePadding, area.min);
            max = Vector2.Min(max + Vector2.one * HolePadding, area.max);
            hole = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }

        // Pieces are anchored at the root's center with a bottom-left pivot, so local coordinates apply directly.
        private static void SetRect(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchoredPosition = new Vector2(xMin, yMin);
            rt.sizeDelta = new Vector2(Mathf.Max(0f, xMax - xMin), Mathf.Max(0f, yMax - yMin));
        }
    }
}
