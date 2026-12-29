using TMPro;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>One quest step row in the HUD tracker: mark (✓ / ○) and text, colored by state.</summary>
    public sealed class QuestStepView : MonoBehaviour
    {
        [SerializeField] private TMP_Text mark;
        [SerializeField] private TMP_Text text;
        [SerializeField] private ThemeColor markColor;
        [SerializeField] private ThemeColor textColor;
        // The temporary body font has no ✓ (U+2713); √ stands in until Be Vietnam Pro is added.
        [SerializeField] private string doneMark = "√";
        [SerializeField] private string openMark = "○";

        public void Render(QuestStep step)
        {
            mark.text = step.State == QuestStepState.Done ? doneMark : openMark;
            text.text = step.Text;
            var token = Color(step.State);
            markColor.Token = token;
            textColor.Token = token;
        }

        public static ThemeToken Color(QuestStepState state)
        {
            switch (state)
            {
                case QuestStepState.Done: return ThemeToken.Good;
                case QuestStepState.Upcoming: return ThemeToken.InkMuted;
                default: return ThemeToken.Ink;
            }
        }
    }
}
