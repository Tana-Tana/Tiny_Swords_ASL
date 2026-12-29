namespace SignQuest.UI
{
    /// <summary>Mastery milestone of a sign (Mốc thông thạo, GDD 10.4): bronze → silver → gold → diamond.</summary>
    public enum SignMedal
    {
        /// <summary>Not learned yet ("CHƯA HỌC").</summary>
        None,
        /// <summary>Learned, no milestone reached ("MỚI").</summary>
        New,
        Bronze,
        Silver,
        Gold,
        Diamond,
    }

    public static class SignMedals
    {
        /// <summary>Badge text: "ĐỒNG", "MỚI", "CHƯA HỌC".</summary>
        public static string Label(SignMedal medal)
        {
            switch (medal)
            {
                case SignMedal.New: return "MỚI";
                case SignMedal.Bronze: return "ĐỒNG";
                case SignMedal.Silver: return "BẠC";
                case SignMedal.Gold: return "VÀNG";
                case SignMedal.Diamond: return "KIM CƯƠNG";
                default: return "CHƯA HỌC";
            }
        }

        /// <summary>Name in running text: "Đồng", "Kim cương".</summary>
        public static string Name(SignMedal medal)
        {
            switch (medal)
            {
                case SignMedal.Bronze: return "Đồng";
                case SignMedal.Silver: return "Bạc";
                case SignMedal.Gold: return "Vàng";
                case SignMedal.Diamond: return "Kim cương";
                default: return "";
            }
        }

        /// <summary>Badge background. <see cref="SignMedal.None"/> has none (the caller hides it).</summary>
        public static ThemeToken Background(SignMedal medal)
        {
            switch (medal)
            {
                case SignMedal.New: return ThemeToken.Teal;
                case SignMedal.Bronze: return ThemeToken.MedalBronze;
                case SignMedal.Silver: return ThemeToken.MedalSilver;
                case SignMedal.Gold: return ThemeToken.MedalGold;
                case SignMedal.Diamond: return ThemeToken.MedalDiamond;
                default: return ThemeToken.ParchmentDark;
            }
        }

        public static ThemeToken Foreground(SignMedal medal) =>
            medal == SignMedal.New ? ThemeToken.White : medal == SignMedal.None ? ThemeToken.InkMutedAlt : ThemeToken.Ink;
    }
}
