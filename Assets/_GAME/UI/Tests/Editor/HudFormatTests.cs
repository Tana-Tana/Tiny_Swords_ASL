using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class HudFormatTests
    {
        private static readonly PlayerStatus Pim = new PlayerStatus
        {
            Level = 3, Hp = 78, HpMax = 100, Exp = 120, ExpMax = 200, Coins = 145,
        };

        [Test]
        public void TextsMatchTheMockup()
        {
            Assert.AreEqual("HP 78 / 100", HudFormat.Hp(Pim));
            Assert.AreEqual("EXP 120 / 200", HudFormat.Exp(Pim));
            Assert.AreEqual("Lv 3", HudFormat.Level(Pim));
            Assert.AreEqual("CAM · 30 fps", HudFormat.Camera(30));
            Assert.AreEqual("CAM", HudFormat.Camera(0));
        }

        [TestCase(78, 100, 0.78f)]
        [TestCase(150, 100, 1f)]
        [TestCase(-5, 100, 0f)]
        [TestCase(5, 0, 0f)]
        public void RatioIsClamped(int value, int max, float expected) =>
            Assert.AreEqual(expected, HudFormat.Ratio(value, max), 1e-5f);

        [TestCase(59, false)]
        [TestCase(60, true)]
        [TestCase(92, true)]
        public void PassMarkIsSixty(int score, bool passed) => Assert.AreEqual(passed, HudFormat.Passed(score));

        [Test]
        public void StepColorsFollowState()
        {
            Assert.AreEqual(ThemeToken.Good, QuestStepView.Color(QuestStepState.Done));
            Assert.AreEqual(ThemeToken.Ink, QuestStepView.Color(QuestStepState.Current));
            Assert.AreEqual(ThemeToken.InkMuted, QuestStepView.Color(QuestStepState.Upcoming));
        }
    }
}
