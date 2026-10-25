using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI
{
    /// <summary>
    /// "VÙNG MỚI" banner (UI_LAYOUT_SPEC §3.7, NewLocation.dc.html). Not a popup: it does not block input and sits on
    /// the HUD layer. Fades in, stays <see cref="NewAreaModel.Seconds"/> (unscaled time, so Sign Stance does not
    /// slow it), then fades out and hides; Enter starts the fade-out early. Showing it again restarts the timer.
    /// While it shows, the HUD's corner blocks fade out (<see cref="HudCorners"/>) so nothing overlaps.
    /// Render can run before Awake (inactive until shown), so it only uses serialized references.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class NewAreaBanner : UIScreen<NewAreaModel>
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text areaName;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private GameObject pointsPanel;
        [SerializeField] private TMP_Text hideHint;
        [SerializeField] private List<AreaPointCard> points = new List<AreaPointCard>();
        [SerializeField] private GameObject mapNote;

        private ViewPool<AreaPointCard> _pool;
        private float _elapsed;
        private bool _pinned;

        /// <summary>Keeps the banner fully visible until hidden (screenshots, debugging).</summary>
        public void Pin()
        {
            _pinned = true;
            group.alpha = 1f;
            HudCorners.Set(this, 1f);
        }

        protected override void OnClosed() => HudCorners.Set(this, 0f);

        protected override void Render(NewAreaModel m)
        {
            _elapsed = 0f;
            _pinned = false;
            group.alpha = 0f;
            areaName.text = m.Name;
            subtitle.gameObject.SetActive(!string.IsNullOrEmpty(m.Subtitle));
            subtitle.text = m.Subtitle;
            pointsPanel.SetActive(m.Points.Count > 0);
            hideHint.text = m.HideHint;
            if (_pool == null) _pool = new ViewPool<AreaPointCard>(points);
            _pool.Show(m.Points.Count, (card, i) => card.Render(m.Points[i]));
            mapNote.SetActive(m.AddedToMap);
        }

        private void Update()
        {
            if (!IsOpen || Model == null || _pinned) return;
            float duration = Model.Seconds + 2f * NewAreaModel.FadeSeconds;
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                _elapsed = NewAreaModel.SkipTo(_elapsed, duration);

            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= duration)
            {
                Hide();
                return;
            }
            group.alpha = NewAreaModel.Alpha(_elapsed, duration);
            // The bottom card and the big name cover the HUD corners: they fade out as the banner fades in.
            HudCorners.Set(this, group.alpha);
        }
    }
}
