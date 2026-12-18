using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using SignQuest.Audio;

namespace SignQuest.UI
{
    /// <summary>
    /// "Đền Ghi Nhớ" popup (UI_LAYOUT_SPEC §3.8, Shrine.dc.html): save summary and the THANK-YOU / GOODBYE answers
    /// (<see cref="SignChoiceCard"/>s) next to a small camera. Keys 1–2 (or a click) pick an answer; the presenter
    /// also calls <see cref="Pick"/> when a sign is recognized.
    /// Render can run before Awake (inactive until shown), so it only uses serialized references.
    /// </summary>
    public sealed class ShrineScreen : UIScreen<ShrineModel>
    {
        protected override void OnOpened()
        {
            Sound.Play(SoundKeys.WorldShrine);
            Sound.PushMusic(SoundKeys.MusicShrine);
        }

        protected override void OnClosed() => Sound.PopMusic(SoundKeys.MusicShrine);

        [Header("Header")]
        [SerializeField] private TMP_Text header;
        [SerializeField] private GameObject activation;
        [SerializeField] private TMP_Text activationGlyph;
        [SerializeField] private TMP_Text activationScore;
        [SerializeField] private ThemeColor activationScoreColor;
        [SerializeField] private TMP_Text title;

        [Header("Summary")]
        [SerializeField] private List<ShrineStatCard> stats = new List<ShrineStatCard>();
        [SerializeField] private TMP_Text note;

        [Header("Answers")]
        [SerializeField] private List<SignChoiceCard> choices = new List<SignChoiceCard>();

        private ViewPool<ShrineStatCard> _statPool;

        /// <summary>The player picked answer N (<see cref="ShrineModel.ContinueChoice"/>, <see cref="ShrineModel.QuitChoice"/>).</summary>
        public event Action<int> ChoicePicked;

        private void Awake()
        {
            foreach (var card in choices) card.Clicked += Pick;
        }

        /// <summary>Picks an answer as if the player signed it.</summary>
        public void Pick(int index)
        {
            if (Model == null || index < 0 || index >= Model.Choices.Count) return;
            ChoicePicked?.Invoke(index);
        }

        protected override void Render(ShrineModel m)
        {
            header.text = m.Header;
            activation.SetActive(m.HasActivation);
            if (m.HasActivation)
            {
                activationGlyph.text = m.ActivationGlyph;
                bool scored = m.ActivationScore >= 0;
                activationScore.gameObject.SetActive(scored);
                activationScore.text = $"· {m.ActivationScore}";
                if (scored) activationScoreColor.Token = LearnSignModel.ScoreColor(m.ActivationScore);
            }
            title.text = m.Title;

            if (_statPool == null) _statPool = new ViewPool<ShrineStatCard>(stats);
            _statPool.Show(m.Stats.Count, (card, i) => card.Render(m.Stats[i]));
            note.gameObject.SetActive(!string.IsNullOrEmpty(m.Note));
            note.text = m.Note;

            for (int i = 0; i < choices.Count; i++)
            {
                bool used = i < m.Choices.Count;
                choices[i].gameObject.SetActive(used);
                if (used) choices[i].Render(m.Choices[i], i, i == m.Highlighted);
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !IsOpen || UIScreenStack.Instance == null || UIScreenStack.Instance.Top != this) return;
            int key = ChoiceKeys.Pressed(keyboard);
            if (key == 0 || key == 1) Pick(key);
        }
    }
}
