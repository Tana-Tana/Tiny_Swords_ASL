using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SignQuest.Audio;

namespace SignQuest.UI
{
    /// <summary>
    /// Dungeon entrance warning popup (UI_LAYOUT_SPEC §3.9, DungeonWarning.dc.html), yellow or red by
    /// <see cref="DungeonWarningModel.Risk"/>: the band's ribbon and the YES frame follow the risk. Keys 1 (YES) and
    /// 2 (NO) or a click answer; the presenter also calls <see cref="Pick"/> when a sign is recognized. Esc = NO.
    /// Render can run before Awake (inactive until shown), so it only uses serialized references.
    /// </summary>
    public sealed class DungeonWarningScreen : UIScreen<DungeonWarningModel>
    {
        protected override void OnOpened() => Sound.Play(SoundKeys.WorldWarning);

        [Header("Band")]
        [SerializeField] private Image bandRibbon;
        [SerializeField] private Sprite redRibbon;
        [SerializeField] private Sprite yellowRibbon;
        [SerializeField] private TMP_Text headline;
        [SerializeField] private TMP_Text subline;

        [Header("Dungeon")]
        [SerializeField] private TMP_Text dungeonName;
        [SerializeField] private TMP_Text quest;
        [SerializeField] private TMP_Text recommended;
        [SerializeField] private TMP_Text current;
        [SerializeField] private ThemeColor currentColor;
        [SerializeField] private TMP_Text reward;
        [SerializeField] private TMP_Text rewardExtra;

        [Header("Consequences")]
        [SerializeField] private TMP_Text damage;
        [SerializeField] private TMP_Text gap;
        [SerializeField] private TMP_Text expBonus;
        [SerializeField] private TMP_Text signs;

        [Header("Answers")]
        [SerializeField] private Button yesButton;
        [SerializeField] private ThemeColor yesRim;
        [SerializeField] private TMP_Text yesCount;
        [SerializeField] private GameObject yesHighlight;
        [SerializeField] private Button noButton;
        [SerializeField] private GameObject noHighlight;

        /// <summary>YES (<see cref="DungeonWarningModel.YesChoice"/>) or NO was signed / clicked.</summary>
        public event Action<int> ChoicePicked;

        private void Awake()
        {
            yesButton.onClick.AddListener(() => Pick(DungeonWarningModel.YesChoice));
            noButton.onClick.AddListener(() => Pick(DungeonWarningModel.NoChoice));
        }

        public void Pick(int index)
        {
            if (Model != null) ChoicePicked?.Invoke(index);
        }

        /// <summary>Esc means turning back.</summary>
        public override void OnEscape() => Pick(DungeonWarningModel.NoChoice);

        protected override void Render(DungeonWarningModel m)
        {
            bool red = m.Risk == DungeonRisk.Red;
            bandRibbon.sprite = red ? redRibbon : yellowRibbon;
            headline.text = m.Headline;
            subline.text = m.Subline;

            dungeonName.text = m.DungeonName;
            quest.gameObject.SetActive(!string.IsNullOrEmpty(m.Quest));
            quest.text = m.Quest;
            recommended.text = DungeonWarningModel.LevelLabel(m.RecommendedLevel);
            current.text = DungeonWarningModel.LevelLabel(m.PlayerLevel);
            currentColor.Token = m.LevelGap > 0 ? ThemeToken.HpRed : ThemeToken.Ink;
            reward.text = m.Reward;
            rewardExtra.gameObject.SetActive(!string.IsNullOrEmpty(m.RewardExtra));
            rewardExtra.text = m.RewardExtra;

            damage.text = m.DamageLabel;
            gap.text = m.GapLabel;
            expBonus.text = m.ExpLabel;
            signs.text = m.SignsLabel;

            // NO is the safe answer (teal); YES is framed red when it is really dangerous.
            yesRim.Token = red ? ThemeToken.HpRed : ThemeToken.InkBorder;
            yesCount.text = m.YesCountLabel;
            yesHighlight.SetActive(m.Highlighted == DungeonWarningModel.YesChoice);
            noHighlight.SetActive(m.Highlighted == DungeonWarningModel.NoChoice);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !IsOpen || UIScreenStack.Instance == null || UIScreenStack.Instance.Top != this) return;
            int key = ChoiceKeys.Pressed(keyboard);
            if (key == 0) Pick(DungeonWarningModel.YesChoice);
            else if (key == 1) Pick(DungeonWarningModel.NoChoice);
        }
    }
}
