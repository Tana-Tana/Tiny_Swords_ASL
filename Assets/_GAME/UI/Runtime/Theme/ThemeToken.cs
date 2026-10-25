namespace SignQuest.UI
{
    /// <summary>Color tokens of UI_LAYOUT_SPEC §1.1. Values live in <see cref="UITheme"/>.</summary>
    public enum ThemeToken
    {
        Parchment,
        ParchmentDark,
        ParchmentDarkAlt,
        Ink,
        InkBorder,
        InkMuted,
        InkMutedAlt,
        Night,
        NightPanel,
        NightPanelAlt,
        CamBg,
        CamBgAlt,
        Teal,
        Gold,
        Cyan,
        HpRed,
        Good,
        HintBg,
        HintBorder,
        MedalBronze,
        MedalSilver,
        MedalGold,
        MedalDiamond,
        /// <summary>Full-screen dim behind popups, rgba(12,16,26,0.62).</summary>
        Overlay,
        White,
        /// <summary>Muted slate on night backgrounds: practice turns not reached yet, chip borders.</summary>
        Slate,
        /// <summary>"Không chắc": an attempt the model was unsure about.</summary>
        Unsure,
    }

    /// <summary>Which typeface a text uses: Vietnamese body text, or the pixel font for sign names and mode titles.</summary>
    public enum ThemeFont
    {
        Body,
        Pixel,
    }
}
