using System;
using TMPro;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>
    /// Colors and fonts of the UI (UI_LAYOUT_SPEC §1.1, §1.2). <see cref="ThemeColor"/> and <see cref="ThemeText"/>
    /// read it, so changing a value here restyles every prefab. The asset lives at Resources/UITheme.
    /// </summary>
    [CreateAssetMenu(menuName = "SignQuest/UI Theme", fileName = "UITheme")]
    public sealed class UITheme : ScriptableObject
    {
        public const string ResourcePath = "UITheme";

        [Header("Fonts")]
        [Tooltip("Every Vietnamese text. Needs U+00C0–U+01B0 and U+1E00–U+1EFF (Dynamic atlas).")]
        public TMP_FontAsset bodyFont;
        [Tooltip("Sign names (HELLO, T…) and mode titles (SIGN STANCE). ASCII only.")]
        public TMP_FontAsset pixelFont;
        [Tooltip("Body font with a dark outline, for light text over Tiny Swords art.")]
        public Material bodyOutline;
        [Tooltip("Pixel font with a dark outline.")]
        public Material pixelOutline;

        [Header("Parchment / ink")]
        public Color parchment = Hex("#F4E7C9");
        public Color parchmentDark = Hex("#EADBB7");
        public Color parchmentDarkAlt = Hex("#EFE0BD");
        public Color ink = Hex("#2B1D12");
        public Color inkBorder = Hex("#3B2A1E");
        public Color inkMuted = Hex("#45331F"); // darker than the mockup (#5A4632): readable on paper with the pixel font
        public Color inkMutedAlt = Hex("#5A3D24");

        [Header("Night")]
        public Color night = Hex("#2E3A5A");
        public Color nightPanel = Hex("#1E2433");
        public Color nightPanelAlt = Hex("#1E2840");
        public Color camBg = Hex("#11161F");
        public Color camBgAlt = Hex("#0B0E15");

        [Header("Accents")]
        public Color teal = Hex("#23707A");
        public Color gold = Hex("#F2C25B");
        public Color cyan = Hex("#8FD3DC");
        public Color hpRed = Hex("#B3261E");
        public Color good = Hex("#3E7D3A");
        public Color hintBg = Hex("#FFF4DC");
        public Color hintBorder = Hex("#B07A12");

        [Header("Medals")]
        public Color medalBronze = Hex("#C98A5A");
        public Color medalSilver = Hex("#C9CFD8");
        public Color medalGold = Hex("#E8B23A");
        public Color medalDiamond = Hex("#8FD3DC");

        [Header("Misc")]
        public Color overlay = new Color(12f / 255f, 16f / 255f, 26f / 255f, 0.62f);
        public Color slate = Hex("#4A5A7A");
        public Color unsure = Hex("#9AA3B0");

        private static UITheme _default;

        /// <summary>The theme in Resources. Null if the asset is missing.</summary>
        public static UITheme Default
        {
            get
            {
                if (_default == null) _default = Resources.Load<UITheme>(ResourcePath);
                return _default;
            }
        }

        public Color Get(ThemeToken token)
        {
            switch (token)
            {
                case ThemeToken.Parchment: return parchment;
                case ThemeToken.ParchmentDark: return parchmentDark;
                case ThemeToken.ParchmentDarkAlt: return parchmentDarkAlt;
                case ThemeToken.Ink: return ink;
                case ThemeToken.InkBorder: return inkBorder;
                case ThemeToken.InkMuted: return inkMuted;
                case ThemeToken.InkMutedAlt: return inkMutedAlt;
                case ThemeToken.Night: return night;
                case ThemeToken.NightPanel: return nightPanel;
                case ThemeToken.NightPanelAlt: return nightPanelAlt;
                case ThemeToken.CamBg: return camBg;
                case ThemeToken.CamBgAlt: return camBgAlt;
                case ThemeToken.Teal: return teal;
                case ThemeToken.Gold: return gold;
                case ThemeToken.Cyan: return cyan;
                case ThemeToken.HpRed: return hpRed;
                case ThemeToken.Good: return good;
                case ThemeToken.HintBg: return hintBg;
                case ThemeToken.HintBorder: return hintBorder;
                case ThemeToken.MedalBronze: return medalBronze;
                case ThemeToken.MedalSilver: return medalSilver;
                case ThemeToken.MedalGold: return medalGold;
                case ThemeToken.MedalDiamond: return medalDiamond;
                case ThemeToken.Overlay: return overlay;
                case ThemeToken.White: return Color.white;
                case ThemeToken.Slate: return slate;
                case ThemeToken.Unsure: return unsure;
                default: throw new ArgumentOutOfRangeException(nameof(token), token, null);
            }
        }

        public TMP_FontAsset Get(ThemeFont font) => font == ThemeFont.Pixel ? pixelFont : bodyFont;

        public Material GetOutline(ThemeFont font) => font == ThemeFont.Pixel ? pixelOutline : bodyOutline;

        /// <summary>
        /// Sets the font, a CSS weight (400/600/800) and optionally the outlined material. Uses the font asset's
        /// weight table when it has that typeface; otherwise weights ≥ 700 fall back to TMP's synthesized bold and
        /// lighter ones stay regular.
        /// </summary>
        public void ApplyFont(TMP_Text text, ThemeFont font, int cssWeight, bool outline = false)
        {
            var asset = Get(font);
            if (asset != null && text.font != asset) text.font = asset;
            if (asset != null)
            {
                var outlined = outline ? GetOutline(font) : null;
                var material = outlined != null ? outlined : asset.material;
                if (text.fontSharedMaterial != material) text.fontSharedMaterial = material;
            }

            var style = text.fontStyle & ~FontStyles.Bold;
            if (HasTypeface(asset, cssWeight))
            {
                text.fontWeight = (FontWeight)RoundWeight(cssWeight);
            }
            else
            {
                text.fontWeight = FontWeight.Regular;
                if (cssWeight >= 700) style |= FontStyles.Bold;
            }
            text.fontStyle = style;
        }

        private static bool HasTypeface(TMP_FontAsset asset, int cssWeight)
        {
            if (asset == null) return false;
            int weight = RoundWeight(cssWeight);
            if (weight == 400) return true;
            var table = asset.fontWeightTable;
            int index = weight / 100;
            return table != null && index < table.Length && table[index].regularTypeface != null;
        }

        private static int RoundWeight(int cssWeight) => Mathf.Clamp(Mathf.RoundToInt(cssWeight / 100f), 1, 9) * 100;

        public static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out var color))
                throw new ArgumentException($"Not a color: {hex}", nameof(hex));
            return color;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode() => _default = null;
    }
}
