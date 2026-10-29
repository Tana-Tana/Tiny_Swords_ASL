using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// An answer in a conversation: sign name, "phím N" and what it means (UI_LAYOUT_SPEC §2). A teal frame marks
    /// the choice the recognizer currently sees. Clicking it is the keyboard / mouse fallback.
    /// </summary>
    public sealed class SignChoiceCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text glyph;
        [SerializeField] private ThemeColor glyphColor;
        [SerializeField] private TMP_Text key;
        [SerializeField] private TMP_Text meaning;
        [SerializeField] private GameObject highlight;

        private int _index;

        /// <summary>Clicked; carries the choice index.</summary>
        public event Action<int> Clicked;

        private void Awake() => button.onClick.AddListener(() => Clicked?.Invoke(_index));

        public void Render(SignChoiceInfo choice, int index, bool highlighted)
        {
            _index = index;
            glyph.text = choice.Glyph;
            glyphColor.Token = highlighted ? ThemeToken.Teal : ThemeToken.Ink;
            key.text = DialogueModel.KeyLabel(index, choice.Learned);
            meaning.text = choice.Meaning;
            highlight.SetActive(highlighted);
        }
    }
}
