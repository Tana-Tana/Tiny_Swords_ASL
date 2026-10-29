using TMPro;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>Big sign score with its result label and the confidence / stability / speed bars (UI_LAYOUT_SPEC §2).</summary>
    public sealed class SignScoreMeter : MonoBehaviour
    {
        [SerializeField] private TMP_Text score;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform confidenceFill;
        [SerializeField] private TMP_Text confidenceValue;
        [SerializeField] private RectTransform stabilityFill;
        [SerializeField] private TMP_Text stabilityValue;
        [SerializeField] private RectTransform speedFill;
        [SerializeField] private TMP_Text speedValue;

        /// <summary>Shows <paramref name="result"/> with its <paramref name="resultLabel"/>; null shows dashes (not signed yet).</summary>
        public void Render(SignScoreResult result, string resultLabel)
        {
            bool has = result != null;
            score.text = has ? result.Score.ToString() : "–";
            label.text = has ? resultLabel : "Chưa ký";
            Part(confidenceFill, confidenceValue, has ? result.Confidence : 0f, has);
            Part(stabilityFill, stabilityValue, has ? result.Stability : 0f, has);
            Part(speedFill, speedValue, has ? result.Speed : 0f, has);
        }

        private static void Part(RectTransform fill, TMP_Text value, float ratio, bool has)
        {
            ratio = Mathf.Clamp01(ratio);
            fill.anchorMax = new Vector2(ratio, fill.anchorMax.y);
            value.text = has ? UIFormat.Fraction(ratio) : "–";
        }
    }
}
