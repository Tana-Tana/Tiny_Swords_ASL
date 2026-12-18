using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// Practice popup (UI_LAYOUT_SPEC §3.6, Station.dc.html), two variants: a station round with the phase bar, or
    /// one sign opened from the Sign Book. Left: the sign, <see cref="SignVideoView"/> (hidden in "Kiểm tra nhanh")
    /// and <see cref="HintPanel"/>; middle: the camera with the hold timer and the top two guesses, then the last
    /// attempt; right: how to sign it, progress to the next medal with the last 10 attempts, where it is met.
    /// Render can run before Awake (inactive until shown), so it only uses serialized references.
    /// </summary>
    public sealed class PracticeScreen : UIScreen<PracticeModel>, ISignFxAnchors
    {
        [Serializable]
        private sealed class PhaseRefs
        {
            public LayoutElement element;
            public List<ThemeColor> turns = new List<ThemeColor>();
            public TMP_Text label;
            public ThemeColor labelColor;
        }

        [Header("Top bar")]
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private TMP_Text daily;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject phaseBar;
        [SerializeField] private List<PhaseRefs> phases = new List<PhaseRefs>();

        [Header("Left column")]
        [SerializeField] private TMP_Text glyph;
        [SerializeField] private LayoutElement glyphElement;
        [Tooltip("Glyph font size in canvas units by SignBookModel.GlyphSizeIndex (mockup 72 px for letters).")]
        [SerializeField] private float[] glyphSizes = { 108f, 45f, 33f };
        [Tooltip("Letters sit in a fixed-width column; words take the width they need.")]
        [SerializeField] private float letterGlyphWidth = 96f;
        [SerializeField] private TMP_Text kindBadge;
        [SerializeField] private Image medalBadge;
        [SerializeField] private ThemeColor medalBadgeColor;
        [SerializeField] private TMP_Text medalText;
        [SerializeField] private ThemeColor medalTextColor;
        [SerializeField] private TMP_Text learnedAt;
        [SerializeField] private TMP_Text confused;
        [SerializeField] private SignVideoView video;
        [SerializeField] private HintPanel hint;

        [Header("Camera")]
        [SerializeField] private TMP_Text cameraInfo;
        [SerializeField] private RectTransform holdFill;
        [SerializeField] private TMP_Text holdText;
        [SerializeField] private GameObject guess;
        [SerializeField] private TMP_Text topGlyph;
        [SerializeField] private TMP_Text secondGuess;

        [Header("Last attempt")]
        [SerializeField] private TMP_Text lastGlyph;
        [SerializeField] private ThemeColor lastGlyphColor;
        [SerializeField] private TMP_Text feedback;
        [SerializeField] private Button reportButton;
        [SerializeField] private Button skipButton;

        [Header("Right column")]
        [SerializeField] private TMP_Text handshape;
        [SerializeField] private TMP_Text location;
        [SerializeField] private TMP_Text movement;
        [SerializeField] private GameObject confusablesCaption;
        [SerializeField] private List<ThemeColor> confusables = new List<ThemeColor>();
        [SerializeField] private TMP_Text nextMedal;
        [SerializeField] private TMP_Text mastery;
        [SerializeField] private RectTransform correctFill;
        [SerializeField] private TMP_Text correctText;
        [SerializeField] private RectTransform accuracyFill;
        [SerializeField] private TMP_Text accuracyText;
        [SerializeField] private AttemptDots recent;
        [SerializeField] private List<Image> seenIn = new List<Image>();

        private ViewPool<ThemeColor> _confusablePool;
        private ViewPool<Image> _seenInPool;
        private ViewPool<ThemeColor>[] _turnPools;

        /// <summary>"← Sổ".</summary>
        public event Action BackRequested;
        /// <summary>"Model nhận sai?": the player thinks the last attempt was judged wrong.</summary>
        public event Action ReportRequested;
        /// <summary>"Bỏ qua": skip this turn.</summary>
        public event Action SkipRequested;

        public RectTransform SignAnchor => glyph != null ? glyph.rectTransform : null;

        private void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            closeButton.onClick.AddListener(Hide);
            reportButton.onClick.AddListener(() => ReportRequested?.Invoke());
            skipButton.onClick.AddListener(() => SkipRequested?.Invoke());
        }

        protected override void Render(PracticeModel m)
        {
            title.text = m.Title;
            subtitle.text = m.Subtitle;
            daily.text = m.DailyLabel;
            RenderPhases(m);

            var sign = m.Sign;
            glyph.text = sign.Glyph;
            int size = SignBookModel.GlyphSizeIndex(sign.Glyph);
            glyph.fontSize = glyphSizes[size];
            glyphElement.preferredWidth = glyphElement.minWidth = size == 0 ? letterGlyphWidth : -1f;
            kindBadge.text = SignCardView.KindLabel(sign.Kind);
            medalBadge.gameObject.SetActive(m.Medal != SignMedal.None);
            medalBadgeColor.Token = SignMedals.Background(m.Medal);
            medalText.text = SignMedals.Label(m.Medal);
            medalTextColor.Token = SignMedals.Foreground(m.Medal);
            SetLine(learnedAt, m.LearnedAtLabel);
            SetLine(confused, m.ConfusedLabel);

            bool showVideo = !m.VideoHidden;
            if (video.gameObject.activeSelf != showVideo)
            {
                video.gameObject.SetActive(showVideo);
                if (showVideo && IsOpen) video.Play();
            }
            video.SetClip(sign.Glyph, sign.Video);
            hint.Render(m.Hint);

            cameraInfo.text = m.CameraFps > 0 ? $"CAM · mirror · {m.CameraFps} fps" : "CAM · mirror";
            holdFill.anchorMax = new Vector2(m.HoldRatio, 1f);
            holdText.text = m.HoldLabel;
            guess.SetActive(!string.IsNullOrEmpty(m.TopGlyph));
            topGlyph.text = m.TopGlyph;
            secondGuess.text = m.SecondLabel;

            bool attempted = !string.IsNullOrEmpty(m.LastGlyph);
            lastGlyph.text = attempted ? m.LastGlyph : "–";
            lastGlyphColor.Token = !attempted ? ThemeToken.InkMuted : m.LastCorrect ? ThemeToken.Good : ThemeToken.HpRed;
            feedback.text = attempted || !string.IsNullOrEmpty(m.Feedback) ? m.Feedback : "Ký thử một lần để xem nhận xét.";

            SetLine(handshape, string.IsNullOrEmpty(sign.Handshape) ? "" : "<b>Hình tay:</b> " + sign.Handshape);
            SetLine(location, string.IsNullOrEmpty(sign.Location) ? "" : "<b>Vị trí:</b> " + sign.Location);
            SetLine(movement, string.IsNullOrEmpty(sign.Movement) ? "" : "<b>Chuyển động:</b> " + sign.Movement);
            confusablesCaption.SetActive(m.Confusables.Count > 0);
            if (_confusablePool == null) _confusablePool = new ViewPool<ThemeColor>(confusables);
            _confusablePool.Show(m.Confusables.Count, (chip, i) =>
            {
                var text = m.Confusables[i];
                chip.Token = text == m.OftenConfusedAs ? ThemeToken.HpRed : ThemeToken.InkBorder;
                chip.GetComponentInChildren<TMP_Text>(true).text = text;
            });

            nextMedal.text = m.NextMedalLabel;
            mastery.text = m.MasteryLabel;
            correctFill.anchorMax = new Vector2(m.CorrectRatio, 1f);
            correctText.text = m.CorrectLabel;
            accuracyFill.anchorMax = new Vector2(m.AccuracyRatio, 1f);
            accuracyText.text = m.AccuracyLabel;
            recent.Render(m.Recent);

            if (_seenInPool == null) _seenInPool = new ViewPool<Image>(seenIn);
            _seenInPool.Show(m.SeenIn.Count, (chip, i) => chip.GetComponentInChildren<TMP_Text>(true).text = m.SeenIn[i]);
        }

        private void RenderPhases(PracticeModel m)
        {
            phaseBar.SetActive(m.IsSession);
            if (!m.IsSession) return;
            if (_turnPools == null)
            {
                _turnPools = new ViewPool<ThemeColor>[phases.Count];
                for (int i = 0; i < phases.Count; i++) _turnPools[i] = new ViewPool<ThemeColor>(phases[i].turns);
            }
            int current = m.CurrentPhase;
            for (int i = 0; i < phases.Count; i++)
            {
                var refs = phases[i];
                bool used = i < m.Phases.Count;
                refs.element.gameObject.SetActive(used);
                if (!used) continue;
                var phase = m.Phases[i];
                // flex: N, so every turn cell has the same width across phases.
                refs.element.flexibleWidth = Mathf.Max(1, phase.Turns.Count);
                _turnPools[i].Show(phase.Turns.Count, (cell, t) => cell.Token = PracticeModel.TurnColor(phase.Turns[t]));
                refs.label.text = m.PhaseLabel(i);
                refs.labelColor.Token = i == current ? ThemeToken.Gold : ThemeToken.Parchment;
            }
        }

        private static void SetLine(TMP_Text text, string value)
        {
            text.gameObject.SetActive(!string.IsNullOrEmpty(value));
            text.text = value;
        }

        protected override void OnOpened()
        {
            _openedFrame = Time.frameCount;
            video.SetHalfSpeed(false);
            if (video.gameObject.activeSelf) video.Play();
        }

        /// <summary>Plays the sample video at 0.5× (hint level 2); opening the popup resets it to 1×.</summary>
        public void SetVideoHalfSpeed(bool value) => video.SetHalfSpeed(value);

        /// <summary>Esc first shrinks an expanded video, then closes the popup.</summary>
        public override void OnEscape()
        {
            if (video.Expanded) video.SetExpanded(false);
            else base.OnEscape();
        }

        // F expands / shrinks the video like on YouTube; keys only reach the top popup. F is also the world's
        // interact key, so the press that opened this popup is ignored.
        private int _openedFrame = -1;

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !IsOpen || Time.frameCount == _openedFrame) return;
            if (UIScreenStack.Instance == null || UIScreenStack.Instance.Top != this) return;
            if (keyboard.fKey.wasPressedThisFrame && video.gameObject.activeInHierarchy) video.ToggleExpanded();
        }

        protected override void OnClosed() => video.Stop();
    }
}
