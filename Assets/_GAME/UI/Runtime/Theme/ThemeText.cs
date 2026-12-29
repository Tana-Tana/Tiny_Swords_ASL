using TMPro;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>
    /// Gives a TMP text the theme font, a CSS weight (400 / 600 / 800) and optionally a dark outline (light text
    /// over Tiny Swords art), see <see cref="UITheme.ApplyFont"/>.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class ThemeText : MonoBehaviour
    {
        [SerializeField] private ThemeFont font;
        [SerializeField] private int weight = 400;
        [SerializeField] private bool outline;

        public void Set(ThemeFont value, int cssWeight)
        {
            font = value;
            weight = cssWeight;
            Apply();
        }

        public bool Outline
        {
            get => outline;
            set
            {
                outline = value;
                Apply();
            }
        }

        private void OnEnable() => Apply();

        private void OnValidate() => Apply();

        public void Apply()
        {
            var theme = UITheme.Default;
            if (theme != null) theme.ApplyFont(GetComponent<TMP_Text>(), font, weight, outline);
        }
    }
}
