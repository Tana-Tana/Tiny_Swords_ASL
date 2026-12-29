using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// Hint box that grows with the hint level (GDD 10.1): hidden at level 0, text from level 1, and from level
    /// <see cref="HintInfo.VideoLevel"/> a button that asks for the sample video.
    /// </summary>
    public sealed class HintPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;
        [SerializeField] private Button videoButton;
        [Tooltip("Off where the sample video is already on screen (practice).")]
        [SerializeField] private bool offerVideo = true;

        /// <summary>The video button was clicked.</summary>
        public event Action VideoRequested;

        private void Awake() => videoButton.onClick.AddListener(() => VideoRequested?.Invoke());

        public static string Format(HintInfo hint) => $"<b>Gợi ý mức {hint.Level}:</b> {hint.Text}";

        public void Render(HintInfo hint)
        {
            bool show = hint != null && hint.Level > 0;
            gameObject.SetActive(show);
            if (!show) return;
            text.text = Format(hint);
            videoButton.gameObject.SetActive(offerVideo && hint.Level >= HintInfo.VideoLevel);
        }
    }
}
