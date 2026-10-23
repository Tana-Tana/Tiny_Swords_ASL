using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// A card of the Sign Book grid: glyph, meaning, medal badge and accuracy; a red rim and tag ("HAY SAI") when it
    /// needs review; a dimmed "?" card for a sign not learned yet. Clicking opens practice for that sign.
    /// </summary>
    public sealed class SignBookCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image paper;
        [SerializeField] private TMP_Text glyph;
        [SerializeField] private ThemeColor glyphColor;
        [SerializeField] private TMP_Text meaning;
        [SerializeField] private Image medalBadge;
        [SerializeField] private ThemeColor medalBadgeColor;
        [SerializeField] private TMP_Text medalText;
        [SerializeField] private ThemeColor medalTextColor;
        [SerializeField] private TMP_Text accuracy;
        [SerializeField] private GameObject reviewRim;
        [SerializeField] private GameObject reviewTag;
        [SerializeField] private TMP_Text reviewTagText;
        [Tooltip("Glyph font size in canvas units by GlyphSizeIndex (mockup 40 / 24 / 17 px).")]
        [SerializeField] private float[] glyphSizes = { 60f, 36f, 25.5f };
        [Tooltip("Paper tint of a sign not learned yet.")]
        [SerializeField] private Color lockedTint = new Color(0.84f, 0.76f, 0.64f, 1f);

        public SignBookEntry Entry { get; private set; }

        /// <summary>Clicked; carries the sign.</summary>
        public event Action<SignBookEntry> Clicked;

        private void Awake() => button.onClick.AddListener(() =>
        {
            if (Entry != null) Clicked?.Invoke(Entry);
        });

        public void Render(SignBookEntry entry)
        {
            Entry = entry;
            bool learned = entry.Learned;
            paper.color = learned ? Color.white : lockedTint;
            glyph.text = learned ? entry.Glyph : "?";
            glyph.fontSize = glyphSizes[learned ? SignBookModel.GlyphSizeIndex(entry.Glyph) : 0];
            glyphColor.Token = learned ? ThemeToken.Ink : ThemeToken.InkMutedAlt;
            meaning.text = learned ? entry.Meaning : SignBookModel.LockedMeaning(entry);

            var medal = learned ? entry.Medal : SignMedal.None;
            medalBadge.enabled = medal != SignMedal.None;
            medalBadgeColor.Token = SignMedals.Background(medal);
            medalText.text = SignMedals.Label(medal);
            medalTextColor.Token = SignMedals.Foreground(medal);
            accuracy.text = learned ? SignBookModel.AccuracyLabel(entry.Accuracy) : "";

            reviewRim.SetActive(entry.NeedsReview);
            reviewTag.SetActive(entry.NeedsReview);
            reviewTagText.text = entry.ReviewTag;
        }
    }
}
