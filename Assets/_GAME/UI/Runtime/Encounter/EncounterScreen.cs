using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// Fight / chest popup in its engaged state (UI_LAYOUT_SPEC §3.2, Combat.dc.html): mode title, monster attack
    /// timer, target card, score bands, player HP, the large camera, the sign score, and on the right the sign to
    /// perform with its hint. One prefab for both <see cref="EncounterKind"/>s. Opens through the stack (input
    /// blocked, Esc leaves). The presenter updates the model and calls Refresh, or the lighter
    /// <see cref="SetAttackTimer"/> every frame. Render can run before Awake (the popup is inactive until shown),
    /// so it only uses serialized references.
    /// </summary>
    public sealed class EncounterScreen : UIScreen<EncounterModel>
    {
        [Header("Title")]
        [SerializeField] private Image titleRibbon;
        [SerializeField] private Sprite monsterRibbon;
        [SerializeField] private Sprite chestRibbon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text modeTag;
        [SerializeField] private Button leaveButton;
        [SerializeField] private GameObject attackTimer;
        [SerializeField] private RectTransform attackFill;
        [SerializeField] private TMP_Text attackText;

        [Header("Left column")]
        [SerializeField] private TMP_Text targetName;
        [SerializeField] private TMP_Text targetSub;
        [SerializeField] private GameObject targetHpBar;
        [SerializeField] private RectTransform targetHpFill;
        [SerializeField] private GameObject targetPictureFrame;
        [SerializeField] private Image targetPicture;
        [Tooltip("Shown when the model has no picture (a closed chest).")]
        [SerializeField] private Sprite defaultTargetPicture;
        [SerializeField] private TMP_Text reward;
        [SerializeField] private TMP_Text[] tierLabels = new TMP_Text[SignScoreTiers.Count];
        [SerializeField] private GameObject[] tierHighlights = new GameObject[SignScoreTiers.Count];
        [SerializeField] private RectTransform playerHpFill;
        [SerializeField] private TMP_Text playerHpText;

        [Header("Camera")]
        [SerializeField] private Graphic recognizingDot;
        [SerializeField] private TMP_Text recognizingText;
        [SerializeField] private TMP_Text cameraInfo;
        [SerializeField] private TMP_Text recognized;
        [SerializeField] private SignScoreMeter scoreMeter;

        [Header("Right column")]
        [SerializeField] private SignCardView signCard;
        [SerializeField] private HintPanel hintPanel;
        [SerializeField] private GameObject confusionBox;
        [SerializeField] private TMP_Text confusionText;
        [SerializeField] private Button videoButton;
        [SerializeField] private Button reportButton;

        [SerializeField] private Color recognizingColor = new Color32(0xD9, 0x48, 0x3F, 0xFF);
        [SerializeField] private Color waitingColor = new Color32(0x8A, 0x8F, 0x99, 0xFF);

        /// <summary>"Tab · video mẫu" or the hint's video button.</summary>
        public event Action VideoRequested;
        /// <summary>"Model nhận sai?": the player reports a wrong recognition.</summary>
        public event Action ReportRequested;

        private void Awake()
        {
            leaveButton.onClick.AddListener(OnEscape);
            videoButton.onClick.AddListener(() => VideoRequested?.Invoke());
            reportButton.onClick.AddListener(() => ReportRequested?.Invoke());
            hintPanel.VideoRequested += () => VideoRequested?.Invoke();
        }

        protected override void Render(EncounterModel m)
        {
            bool monster = m.Kind == EncounterKind.Monster;
            titleRibbon.sprite = monster ? monsterRibbon : chestRibbon;
            title.text = EncounterFormat.Title(m.Kind);
            modeTag.text = EncounterFormat.Tag(m.Kind);
            attackTimer.SetActive(monster);
            if (monster) SetAttackTimer(m.AttackProgress, m.AttackSecondsLeft);

            targetName.text = m.TargetName;
            targetSub.text = m.TargetSub;
            targetHpBar.SetActive(monster);
            SetFill(targetHpFill, Ratio(m.TargetHp, m.TargetHpMax));
            targetPictureFrame.SetActive(!monster);
            targetPicture.sprite = m.TargetPicture != null ? m.TargetPicture : defaultTargetPicture;
            reward.text = EncounterFormat.Reward(m);
            int currentTier = m.Score != null ? SignScoreTiers.Index(m.Score.Score) : -1;
            for (int i = 0; i < SignScoreTiers.Count; i++)
            {
                tierLabels[i].text = EncounterFormat.TierLabel(m.Kind, i);
                tierHighlights[i].SetActive(i == currentTier);
            }
            SetFill(playerHpFill, Ratio(m.PlayerHp, m.PlayerHpMax));
            playerHpText.text = EncounterFormat.PlayerHp(m);

            RenderRecognition(m);

            signCard.Render(m.Sign);
            hintPanel.Render(m.Hint);
            bool confusion = !string.IsNullOrEmpty(m.Confusion);
            confusionBox.SetActive(confusion);
            if (confusion) confusionText.text = "<b>Hay nhầm:</b> " + m.Confusion;
        }

        /// <summary>Monster attack countdown, cheap enough to call every frame.</summary>
        public void SetAttackTimer(float progress, float secondsLeft)
        {
            SetFill(attackFill, Mathf.Clamp01(progress));
            attackText.text = EncounterFormat.AttackTimer(Model != null ? Model.TimeScale : 0.25f, secondsLeft);
        }

        private void RenderRecognition(EncounterModel m)
        {
            recognizingDot.color = m.Recognizing ? recognizingColor : waitingColor;
            recognizingText.text = m.Recognizing ? "ĐANG NHẬN DIỆN" : "CHỜ TAY…";
            cameraInfo.text = m.CameraFps > 0 ? $"mirror · {m.CameraFps} fps" : "mirror";
            recognized.text = string.IsNullOrEmpty(m.Recognized) ? "–" : m.Recognized;
            scoreMeter.Render(m.Score, m.Score != null ? EncounterFormat.ScoreLabel(m.Kind, m.Score.Score) : null);
        }

        private static float Ratio(int value, int max) => max > 0 ? Mathf.Clamp01((float)value / max) : 0f;

        private static void SetFill(RectTransform fill, float ratio) =>
            fill.anchorMax = new Vector2(ratio, fill.anchorMax.y);
    }
}
