using System;
using TMPro;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>What <see cref="LearnSignGate"/> needs from the lesson popup (a fake in tests).</summary>
    public interface ILearnSignView
    {
        void Show(LearnSignModel model);
        void Refresh();
        void Hide();
        /// <summary>The popup closed, by <see cref="Hide"/> or by the player (Esc).</summary>
        event Action ViewClosed;
    }

    /// <summary>
    /// "Học ký hiệu mới" full-screen popup (UI_LAYOUT_SPEC §3.4, NewSign.dc.html): context and the 3 progress dots
    /// on top, sample video on the left, the player's camera and the last attempt in the middle, how to sign it
    /// on the right. Renders a <see cref="LearnSignModel"/>; <see cref="LearnSignGate"/> drives it.
    /// Render can run before Awake (inactive until shown), so it only uses serialized references.
    /// </summary>
    public sealed class LearnSignScreen : UIScreen<LearnSignModel>, ILearnSignView
    {
        [Header("Top bar")]
        [SerializeField] private TMP_Text context;
        [SerializeField] private AttemptDots dots;

        [Header("Video and camera")]
        [SerializeField] private SignVideoView video;
        [SerializeField] private TMP_Text cameraInfo;
        [SerializeField] private GameObject lastAttempt;
        [SerializeField] private TMP_Text lastScore;
        [SerializeField] private ThemeColor lastScoreColor;
        [SerializeField] private TMP_Text feedback;

        [Header("How to sign")]
        [SerializeField] private TMP_Text kindBadge;
        [SerializeField] private TMP_Text glyph;
        [SerializeField] private TMP_Text meaning;
        [SerializeField] private TMP_Text handshape;
        [SerializeField] private TMP_Text location;
        [SerializeField] private TMP_Text movement;
        [SerializeField] private GameObject confusable;
        [SerializeField] private TMP_Text confusableGlyph;
        [SerializeField] private TMP_Text confusableNote;
        [SerializeField] private GameObject reward;
        [SerializeField] private TMP_Text rewardText;

        public event Action ViewClosed;

        protected override void Render(LearnSignModel m)
        {
            var lesson = m.Lesson;
            context.text = m.Context;
            dots.Render(m.Dots());

            video.SetClips(lesson.Glyph, lesson.Video, lesson.VideoAngle);
            cameraInfo.text = m.CameraFps > 0 ? $"CAM CỦA BẠN · mirror · {m.CameraFps} fps" : "CAM CỦA BẠN · mirror";
            bool attempted = m.LastScore >= 0;
            lastAttempt.SetActive(attempted || !string.IsNullOrEmpty(m.Feedback));
            lastScore.text = attempted ? m.LastScore.ToString() : "–";
            if (attempted) lastScoreColor.Token = LearnSignModel.ScoreColor(m.LastScore);
            feedback.text = m.Feedback;

            kindBadge.text = SignCardView.KindLabel(lesson.Kind);
            glyph.text = lesson.Glyph;
            meaning.text = lesson.Meaning;
            handshape.text = lesson.Handshape;
            location.text = lesson.Location;
            movement.text = lesson.Movement;
            bool hasConfusable = !string.IsNullOrEmpty(lesson.ConfusableGlyph);
            confusable.SetActive(hasConfusable);
            if (hasConfusable)
            {
                confusableGlyph.text = lesson.ConfusableGlyph + ":";
                confusableNote.text = lesson.ConfusableNote;
            }
            reward.SetActive(!string.IsNullOrEmpty(lesson.FirstReward));
            rewardText.text = "<b>Lần đầu học</b> " + lesson.FirstReward;
        }

        protected override void OnOpened() => video.Play();

        protected override void OnClosed()
        {
            video.Stop();
            ViewClosed?.Invoke();
        }
    }
}
