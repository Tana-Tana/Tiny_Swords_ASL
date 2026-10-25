using TMPro;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>A box of the shrine's save summary: caption and value; red frame and caption when it needs attention.</summary>
    public sealed class ShrineStatCard : MonoBehaviour
    {
        [SerializeField] private TMP_Text caption;
        [SerializeField] private ThemeColor captionColor;
        [SerializeField] private TMP_Text value;
        [SerializeField] private GameObject warnRim;

        public void Render(ShrineStat stat)
        {
            caption.text = stat.Caption;
            captionColor.Token = stat.Warn ? ThemeToken.HpRed : ThemeToken.InkMutedAlt;
            value.text = stat.Value;
            warnRim.SetActive(stat.Warn);
        }
    }
}
