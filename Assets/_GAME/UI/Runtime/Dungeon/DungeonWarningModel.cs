using System.Globalization;

namespace SignQuest.UI
{
    /// <summary>How far below the recommended level the player is (GDD 9.4).</summary>
    public enum DungeonRisk
    {
        /// <summary>At or above the recommended level: no warning.</summary>
        None,
        /// <summary>1–2 levels short: "HƠI KHÓ", YES signed once.</summary>
        Yellow,
        /// <summary>3+ levels short: "RẤT NGUY HIỂM", YES signed twice. Never a hard block.</summary>
        Red,
    }

    /// <summary>
    /// Dungeon entrance warning (UI_LAYOUT_SPEC §3.9, DungeonWarning.dc.html): colored band by risk, the dungeon,
    /// recommended vs current level and reward, the consequences (monster damage, EXP bonus, signs needed), and the
    /// YES (go in anyway) / NO (turn back) answers next to a small camera.
    /// </summary>
    public sealed class DungeonWarningModel
    {
        public const int YesChoice = 0;
        public const int NoChoice = 1;
        /// <summary>Monster damage grows 15% and the EXP bonus 10% per missing level (the mockup's two cases: 1 → ×1,15 / +10%, 3 → ×1,45 / +30%).</summary>
        public const float DamagePerLevel = 0.15f;
        public const int ExpBonusPerLevel = 10;

        /// <summary>"D1 · Hầm Rễ Cây".</summary>
        public string DungeonName;
        /// <summary>"M08 · Thử thách thứ nhất"; empty hides it.</summary>
        public string Quest;
        public int RecommendedLevel;
        public int PlayerLevel;
        /// <summary>"100 coin · 300 EXP" and the extra line ("Ấn Đất").</summary>
        public string Reward;
        public string RewardExtra;
        /// <summary>"rune A–I, OPEN, HOT".</summary>
        public string SignsNeeded;
        /// <summary>Times YES has been signed so far.</summary>
        public int YesSigned;
        /// <summary>Answer the recognizer currently sees; -1 for none.</summary>
        public int Highlighted = -1;

        public int LevelGap => RecommendedLevel > PlayerLevel ? RecommendedLevel - PlayerLevel : 0;

        public DungeonRisk Risk => RiskFor(LevelGap);

        public static DungeonRisk RiskFor(int gap) => gap >= 3 ? DungeonRisk.Red : gap >= 1 ? DungeonRisk.Yellow : DungeonRisk.None;

        public string Headline => Risk == DungeonRisk.Red ? "RẤT NGUY HIỂM" : Risk == DungeonRisk.Yellow ? "HƠI KHÓ" : "SẴN SÀNG";

        public string Subline => Risk == DungeonRisk.Red ? "Thiếu từ 3 Lv trở lên · không chặn cứng"
            : Risk == DungeonRisk.Yellow ? "Thiếu 1–2 Lv"
            : "Đủ cấp khuyến nghị";

        public static string LevelLabel(int level) => "Lv " + level.ToString(CultureInfo.InvariantCulture);

        /// <summary>×1,45 for 3 missing levels.</summary>
        public float DamageMultiplier => 1f + DamagePerLevel * LevelGap;

        public string DamageLabel => $"Sát thương quái ×{UIFormat.Fraction(DamageMultiplier)}";

        public string GapLabel => $"thiếu {LevelGap} Lv";

        public string ExpLabel => $"EXP thưởng +{ExpBonusPerLevel * LevelGap}%";

        public string SignsLabel => "Ký hiệu cần: " + SignsNeeded;

        /// <summary>Red asks for YES twice so it is not signed by accident.</summary>
        public int YesRequired => Risk == DungeonRisk.Red ? 2 : 1;

        /// <summary>"ký 2 lần · 0/2" or "ký 1 lần".</summary>
        public string YesCountLabel => YesRequired > 1 ? $"ký {YesRequired} lần · {YesSigned}/{YesRequired}" : "ký 1 lần";

        /// <summary>One more YES signed; true once enough to go in.</summary>
        public bool SignYes()
        {
            if (YesSigned < YesRequired) YesSigned++;
            return YesSigned >= YesRequired;
        }
    }
}
