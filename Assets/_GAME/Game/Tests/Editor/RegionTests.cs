using System.Collections.Generic;
using NUnit.Framework;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game.Tests
{
    public sealed class RegionTests
    {
        private static RegionData Region(string id, string name, int level = 1) =>
            new RegionData { Id = id, Name = name, Subtitle = "Chương 0", RecommendedLevel = level };

        private static readonly RegionData Village = Region("lang-khoi-dau", "Làng Khởi Đầu");
        private static readonly RegionData Shrine = Region("den", "Sân Đền");

        private static RegionMap Map() => new RegionMap(new List<(RegionData, Rect)>
        {
            (Village, Rect.MinMaxRect(9, -17, 30, 6)),
            (Shrine, Rect.MinMaxRect(24, -6, 27, -3)),
        });

        [Test]
        public void Locate_PicksSmallestContainingRect()
        {
            Assert.AreSame(Shrine, Map().Locate(new Vector2(25.5f, -4.5f)));
            Assert.AreSame(Village, Map().Locate(new Vector2(20f, -8f)));
        }

        [Test]
        public void Locate_Outside_Null()
        {
            Assert.IsNull(Map().Locate(new Vector2(-40f, 0f)));
        }

        [Test]
        public void OutsideBanner_FirstTime_Shows()
        {
            Assert.IsTrue(RegionRules.ShowOutsideBanner(5f, float.NegativeInfinity));
        }

        [Test]
        public void OutsideBanner_Within30s_Hidden()
        {
            Assert.IsFalse(RegionRules.ShowOutsideBanner(29f, 0f));
        }

        [Test]
        public void OutsideBanner_After30s_Shows()
        {
            Assert.IsTrue(RegionRules.ShowOutsideBanner(30.5f, 0f));
        }

        [Test]
        public void LevelWarning_OneShort_HoiKho()
        {
            Assert.AreEqual("Hầm D1 đề nghị Lv 4 · Pim đang Lv 3 (HƠI KHÓ)", RegionRules.LevelWarning(Region("ham-d1", "Hầm D1", 4), 3));
            StringAssert.EndsWith("(RẤT NGUY HIỂM)", RegionRules.LevelWarning(Region("ham-d1", "Hầm D1", 4), 1));
        }

        [Test]
        public void LevelWarning_Enough_Null()
        {
            Assert.IsNull(RegionRules.LevelWarning(Region("lang", "Làng", 2), 2));
            Assert.IsNull(RegionRules.LevelWarning(null, 1));
        }

        [Test]
        public void Banner_CopiesPointsAndHidden()
        {
            var r = Region("lau-dai", "Lâu Đài Bình Minh");
            r.Points.Add(new RegionPoint { Kind = AreaPointKind.Place, Name = "Học Viện", Detail = "Dạy chữ B, C, L, I" });
            r.Points.Add(new RegionPoint { Kind = AreaPointKind.Chest, Name = "Rương ẩn", Detail = "?", Hidden = true });
            var m = RegionRules.Banner(r);
            Assert.AreEqual("Lâu Đài Bình Minh", m.Name);
            Assert.AreEqual("Chương 0", m.Subtitle);
            Assert.AreEqual(2, m.Points.Count);
            Assert.AreEqual("Học Viện", m.Points[0].Name);
            Assert.IsTrue(m.Points[1].Hidden);
            Assert.AreEqual(AreaPointKind.Chest, m.Points[1].Kind);
        }

        [Test]
        public void OutsideBanner_NamesChapter2()
        {
            var m = RegionRules.OutsideBanner();
            Assert.AreEqual(RegionRules.OutsideName, m.Name);
            Assert.AreEqual(0, m.Points.Count);
        }
    }
}
