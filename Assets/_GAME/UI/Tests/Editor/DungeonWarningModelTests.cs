using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class DungeonWarningModelTests
    {
        private static DungeonWarningModel At(int level) =>
            new DungeonWarningModel { RecommendedLevel = 4, PlayerLevel = level, SignsNeeded = "rune A–I, OPEN, HOT" };

        [TestCase(1, DungeonRisk.Red)]
        [TestCase(2, DungeonRisk.Yellow)]
        [TestCase(3, DungeonRisk.Yellow)]
        [TestCase(4, DungeonRisk.None)]
        [TestCase(6, DungeonRisk.None)]
        public void RiskFollowsTheMissingLevels(int level, DungeonRisk risk) => Assert.AreEqual(risk, At(level).Risk);

        [Test]
        public void RedMatchesTheMockup()
        {
            var red = At(1);
            Assert.AreEqual("RẤT NGUY HIỂM", red.Headline);
            Assert.AreEqual("Thiếu từ 3 Lv trở lên · không chặn cứng", red.Subline);
            Assert.AreEqual("Sát thương quái ×1,45", red.DamageLabel);
            Assert.AreEqual("thiếu 3 Lv", red.GapLabel);
            Assert.AreEqual("EXP thưởng +30%", red.ExpLabel);
            Assert.AreEqual("ký 2 lần · 0/2", red.YesCountLabel);
            Assert.AreEqual("Ký hiệu cần: rune A–I, OPEN, HOT", red.SignsLabel);
        }

        [Test]
        public void YellowMatchesTheMockup()
        {
            var yellow = At(3);
            Assert.AreEqual("HƠI KHÓ", yellow.Headline);
            Assert.AreEqual("Sát thương quái ×1,15", yellow.DamageLabel);
            Assert.AreEqual("EXP thưởng +10%", yellow.ExpLabel);
            Assert.AreEqual("ký 1 lần", yellow.YesCountLabel);
        }

        [Test]
        public void RedNeedsYesTwice()
        {
            var red = At(1);
            Assert.IsFalse(red.SignYes());
            Assert.AreEqual("ký 2 lần · 1/2", red.YesCountLabel);
            Assert.IsTrue(red.SignYes());
            Assert.IsTrue(At(3).SignYes());
        }

        [Test]
        public void LevelLabel() => Assert.AreEqual("Lv 4", DungeonWarningModel.LevelLabel(4));
    }
}
