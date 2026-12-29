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
    /// NPC conversation popup (UI_LAYOUT_SPEC §3.3, Dialogue.dc.html): "NHÂN VẬT MỚI" card on the first meeting,
    /// dialogue box with portrait, quest step, the line and 1–3 <see cref="SignChoiceCard"/>s, and the medium camera.
    /// Keys 1–3 (or a click) pick a choice; the presenter also calls <see cref="Pick"/> when a sign is recognized.
    /// Render can run before Awake (inactive until shown), so it only uses serialized references.
    /// </summary>
    public sealed class DialogueScreen : UIScreen<DialogueModel>
    {
        private string _lastLine;

        protected override void OnClosed() => _lastLine = null;

        [Header("First meeting")]
        [SerializeField] private GameObject introCard;
        [SerializeField] private TMP_Text introChapter;
        [SerializeField] private TMP_Text introName;
        [SerializeField] private TMP_Text introDescription;
        [SerializeField] private TMP_Text introLocation;
        [SerializeField] private GameObject introTeaches;
        [SerializeField] private TMP_Text introTeachesText;

        [Header("Dialogue box")]
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text npcName;
        [SerializeField] private GameObject questRow;
        [SerializeField] private TMP_Text quest;
        [SerializeField] private TMP_Text step;
        [SerializeField] private TMP_Text line;
        [SerializeField] private List<SignChoiceCard> choices = new List<SignChoiceCard>();

        [Header("Camera")]
        [SerializeField] private TMP_Text cameraStatus;

        /// <summary>The player picked choice N (key, click or <see cref="Pick"/>).</summary>
        public event Action<int> ChoicePicked;

        private void Awake()
        {
            foreach (var card in choices) card.Clicked += Pick;
        }

        /// <summary>Picks a choice as if the player signed it.</summary>
        public void Pick(int index)
        {
            if (Model == null || index < 0 || index >= Model.Choices.Count) return;
            ChoicePicked?.Invoke(index);
        }

        protected override void Render(DialogueModel m)
        {
            var intro = m.FirstMeet;
            introCard.SetActive(intro != null);
            if (intro != null)
            {
                introChapter.text = intro.Chapter;
                introName.text = intro.Name;
                introDescription.text = intro.Description;
                introLocation.text = intro.Location;
                introTeaches.SetActive(!string.IsNullOrEmpty(intro.Teaches));
                introTeachesText.text = intro.Teaches;
            }

            if (m.Portrait != null) portrait.sprite = m.Portrait;
            npcName.text = m.NpcName;
            questRow.SetActive(!string.IsNullOrEmpty(m.Quest));
            quest.text = m.Quest;
            step.text = m.Step;
            line.text = m.Line;
            if (m.Line != _lastLine)
            {
                _lastLine = m.Line;
                Sound.Play(SoundKeys.UiDialogue);
            }
            for (int i = 0; i < choices.Count; i++)
            {
                bool used = i < m.Choices.Count;
                choices[i].gameObject.SetActive(used);
                if (used) choices[i].Render(m.Choices[i], i, i == m.Highlighted);
            }
            cameraStatus.text = m.Recognizing ? "đang nhận diện" : "chờ tay…";
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !IsOpen || UIScreenStackTop() != this) return;
            int key = ChoiceKeys.Pressed(keyboard);
            if (key >= 0) Pick(key);
        }

        // Keys only reach the top popup (a lesson opened over the dialogue takes them).
        private static UIScreen UIScreenStackTop() => UIScreenStack.Instance != null ? UIScreenStack.Instance.Top : null;
    }
}
