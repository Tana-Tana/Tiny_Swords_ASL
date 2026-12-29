using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>Colors a Graphic (Image, RawImage, TMP text) with a <see cref="UITheme"/> token.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Graphic))]
    public sealed class ThemeColor : MonoBehaviour
    {
        [SerializeField] private ThemeToken token;
        [SerializeField, Range(0f, 1f)] private float alpha = 1f;

        public ThemeToken Token
        {
            get => token;
            set
            {
                token = value;
                Apply();
            }
        }

        public void Set(ThemeToken value, float alphaMultiplier = 1f)
        {
            token = value;
            alpha = alphaMultiplier;
            Apply();
        }

        private void OnEnable() => Apply();

        private void OnValidate() => Apply();

        public void Apply()
        {
            var theme = UITheme.Default;
            if (theme == null) return;
            var color = theme.Get(token);
            color.a *= alpha;
            var graphic = GetComponent<Graphic>();
            if (graphic.color != color) graphic.color = color;
        }
    }
}
