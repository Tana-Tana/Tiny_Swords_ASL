using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>
    /// What the HUD says about where Pim is. The world is open: regions name places, warn about their level and
    /// show a banner the first time; they never block. Outside every region of the chapter is "Chương 2".
    /// </summary>
    public static class RegionRules
    {
        public const string OutsideName = "Chương 2 — chưa mở";
        public const string OutsideSubtitle = "Vùng này chưa có nội dung trong bản demo";
        /// <summary>Walking along the chapter's edge does not repeat the "Chương 2" banner more often than this.</summary>
        public const float OutsideRepeatSeconds = 30f;

        public static bool ShowOutsideBanner(float now, float lastShownAt) => now - lastShownAt >= OutsideRepeatSeconds;

        /// <summary>"Hầm D1 đề nghị Lv 4 · Pim đang Lv 3 (HƠI KHÓ)"; null at or above the recommended level.</summary>
        public static string LevelWarning(RegionData region, int level)
        {
            if (region == null) return null;
            var risk = DungeonWarningModel.RiskFor(region.RecommendedLevel - level);
            if (risk == DungeonRisk.None) return null;
            string word = risk == DungeonRisk.Red ? "RẤT NGUY HIỂM" : "HƠI KHÓ";
            return $"{region.Name} đề nghị Lv {region.RecommendedLevel} · Pim đang Lv {level} ({word})";
        }

        public static NewAreaModel Banner(RegionData region)
        {
            var m = new NewAreaModel { Name = region.Name, Subtitle = region.Subtitle, AddedToMap = false };
            foreach (var p in region.Points)
                m.Points.Add(new AreaPoint { Kind = p.Kind, Name = p.Name, Detail = p.Detail, Hidden = p.Hidden });
            return m;
        }

        public static NewAreaModel OutsideBanner() =>
            new NewAreaModel { Name = OutsideName, Subtitle = OutsideSubtitle, AddedToMap = false };
    }
}
