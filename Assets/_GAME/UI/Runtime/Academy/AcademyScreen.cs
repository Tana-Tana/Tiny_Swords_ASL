using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SignQuest.Audio;

namespace SignQuest.UI
{
    /// <summary>
    /// "Học Viện" popup: two columns of sign cards (<see cref="SignBookCard"/>), MỚI and ÔN LẠI. A click picks a card;
    /// Enter picks the next new sign. Render can run before Awake (inactive until shown), so it only uses serialized
    /// references.
    /// </summary>
    public sealed class AcademyScreen : UIScreen<AcademyModel>
    {
        protected override void OnOpened() => Sound.PushMusic(SoundKeys.MusicAcademy);
        protected override void OnClosed() => Sound.PopMusic(SoundKeys.MusicAcademy);

        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text teacher;
        [SerializeField] private TMP_Text newCaption;
        [SerializeField] private TMP_Text reviewCaption;
        [SerializeField] private TMP_Text newEmpty;
        [SerializeField] private TMP_Text reviewEmpty;
        [SerializeField] private List<SignBookCard> newCards = new List<SignBookCard>();
        [SerializeField] private List<SignBookCard> reviewCards = new List<SignBookCard>();
        [SerializeField] private Button closeButton;

        private ViewPool<SignBookCard> _newPool;
        private ViewPool<SignBookCard> _reviewPool;

        /// <summary>A card of the MỚI column.</summary>
        public event Action<SignBookEntry> NewPicked;
        /// <summary>A card of the ÔN LẠI column.</summary>
        public event Action<SignBookEntry> ReviewPicked;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
        }

        /// <summary>Picks the next new sign, as Enter does.</summary>
        public void PickNext()
        {
            if (Model == null || string.IsNullOrEmpty(Model.NextGlyph)) return;
            var entry = Model.New.Find(e => e.Glyph == Model.NextGlyph);
            if (entry != null) NewPicked?.Invoke(entry);
        }

        protected override void Render(AcademyModel m)
        {
            title.text = m.Title;
            teacher.gameObject.SetActive(!string.IsNullOrEmpty(m.Teacher));
            teacher.text = m.Teacher;
            newCaption.text = m.NewCaption;
            reviewCaption.text = m.ReviewCaption;

            if (_newPool == null) _newPool = new ViewPool<SignBookCard>(newCards, c => c.Clicked += e => NewPicked?.Invoke(e));
            if (_reviewPool == null) _reviewPool = new ViewPool<SignBookCard>(reviewCards, c => c.Clicked += e => ReviewPicked?.Invoke(e));
            _newPool.Show(m.New.Count, (card, i) => card.Render(m.New[i]));
            _reviewPool.Show(m.Review.Count, (card, i) => card.Render(m.Review[i]));
            newEmpty.gameObject.SetActive(m.New.Count == 0);
            newEmpty.text = m.NewEmpty;
            reviewEmpty.gameObject.SetActive(m.Review.Count == 0);
            reviewEmpty.text = m.ReviewEmpty;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !IsOpen || UIScreenStack.Instance == null || UIScreenStack.Instance.Top != this) return;
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) PickNext();
        }
    }
}
