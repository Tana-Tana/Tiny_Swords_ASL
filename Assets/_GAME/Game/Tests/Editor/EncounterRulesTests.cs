using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class EncounterRulesTests
    {
        [TestCase(95, 14)]
        [TestCase(90, 14)]
        [TestCase(89, 10)]
        [TestCase(75, 10)]
        [TestCase(74, 7)]
        [TestCase(60, 7)]
        public void Damage_Tiers(int score, int damage) => Assert.AreEqual(damage, EncounterRules.Damage(score));

        [Test]
        public void IsHit_RequiresOkAndPass()
        {
            Assert.IsTrue(EncounterRules.IsHit(PlayerProgressTests.Ok(60)));
            Assert.IsFalse(EncounterRules.IsHit(PlayerProgressTests.Ok(59)));
            Assert.IsFalse(EncounterRules.IsHit(PlayerProgressTests.Wrong("O", 95)));
            Assert.IsFalse(EncounterRules.IsHit(new SignAttempt { Result = AttemptResult.Ok }));
            Assert.IsFalse(EncounterRules.IsHit(null));
        }

        [Test]
        public void NextHintLevel_GrowsOnWrongOnlyAndCapsAt3()
        {
            Assert.AreEqual(2, EncounterRules.NextHintLevel(1, AttemptResult.Wrong));
            Assert.AreEqual(3, EncounterRules.NextHintLevel(3, AttemptResult.Wrong));
            Assert.AreEqual(1, EncounterRules.NextHintLevel(1, AttemptResult.Uncertain));
            Assert.AreEqual(2, EncounterRules.NextHintLevel(2, AttemptResult.Ok));
        }
    }
}
