using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class EncounterFormatTests
    {
        [TestCase(0, 0)]
        [TestCase(59, 0)]
        [TestCase(60, 1)]
        [TestCase(74, 1)]
        [TestCase(75, 2)]
        [TestCase(89, 2)]
        [TestCase(90, 3)]
        [TestCase(100, 3)]
        public void ScoreBands(int score, int tier) => Assert.AreEqual(tier, SignScoreTiers.Index(score));

        [Test]
        public void MonsterTexts()
        {
            Assert.AreEqual("SIGN STANCE", EncounterFormat.Title(EncounterKind.Monster));
            Assert.AreEqual("Ký để ra đòn", EncounterFormat.Tag(EncounterKind.Monster));
            Assert.AreEqual("Đánh goblin", EncounterFormat.PromptAction(EncounterKind.Monster, "goblin"));
            Assert.AreEqual("<60 · Tịt đòn", EncounterFormat.TierLabel(EncounterKind.Monster, 0));
            Assert.AreEqual("75–89 · Mạnh", EncounterFormat.TierLabel(EncounterKind.Monster, 2));
            Assert.AreEqual("Đòn mạnh", EncounterFormat.ScoreLabel(EncounterKind.Monster, 84));
            Assert.AreEqual("Tịt đòn", EncounterFormat.ScoreLabel(EncounterKind.Monster, 40));
        }

        [Test]
        public void ChestTexts()
        {
            Assert.AreEqual("MỞ RƯƠNG", EncounterFormat.Title(EncounterKind.Chest));
            Assert.AreEqual("Ký để giải khoá", EncounterFormat.Tag(EncounterKind.Chest));
            Assert.AreEqual("Mở rương", EncounterFormat.PromptAction(EncounterKind.Chest, "rương"));
            Assert.AreEqual("<60 · Vẫn khoá", EncounterFormat.TierLabel(EncounterKind.Chest, 0));
            Assert.AreEqual("Mở", EncounterFormat.ScoreLabel(EncounterKind.Chest, 70));
            Assert.AreEqual("Perfect", EncounterFormat.ScoreLabel(EncounterKind.Chest, 95));
            Assert.AreEqual("Vẫn khoá", EncounterFormat.ScoreLabel(EncounterKind.Chest, 10));
        }

        [Test]
        public void NumbersUseDecimalComma()
        {
            Assert.AreEqual("Thời gian ×0,25 · quái ra đòn sau 3,2 s", EncounterFormat.AttackTimer(0.25f, 3.2f));
            Assert.AreEqual("Thời gian ×0,25 · quái ra đòn sau 0,0 s", EncounterFormat.AttackTimer(0.25f, -1f));
            Assert.AreEqual("0,88", UIFormat.Fraction(0.88f));
        }

        [Test]
        public void HintAndCardTexts()
        {
            Assert.AreEqual("<b>Gợi ý mức 2:</b> abc", HintPanel.Format(new HintInfo { Level = 2, Text = "abc" }));
            Assert.AreEqual("CHỮ CÁI", SignCardView.KindLabel(SignKind.Letter));
            Assert.AreEqual("TỪ", SignCardView.KindLabel(SignKind.Word));
        }

        [Test]
        public void PlayerHpUsesName()
        {
            var model = new EncounterModel { PlayerHp = 62, PlayerHpMax = 100 };
            Assert.AreEqual("HP Pim 62 / 100", EncounterFormat.PlayerHp(model));
        }
    }
}
