using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class ShrineModelTests
    {
        private static SaveSummary Save(int review) => new SaveSummary
        {
            QuestId = "M07", QuestTitle = "Goblin ở bìa làng", Letters = 12, Words = 13, Seals = 0, SealsTotal = 5,
            Chests = 3, ChestsTotal = 19, Level = 3, Coins = 145, Review = review,
        };

        [Test]
        public void SummaryHasTheSixBoxesOfTheMockup()
        {
            var stats = ShrineModel.Summary(Save(6));
            CollectionAssert.AreEqual(
                new[] { "M07 · Goblin ở bìa làng", "12 chữ · 13 từ", "0 / 5", "3 / 19", "Lv 3 · 145 coin", "6 ký hiệu" },
                stats.ConvertAll(s => s.Value));
            Assert.IsTrue(stats[5].Warn);
            Assert.IsFalse(stats[0].Warn);
        }

        [Test]
        public void NothingToReviewIsNotAWarning()
        {
            var review = ShrineModel.Summary(Save(0))[5];
            Assert.AreEqual("Không có", review.Value);
            Assert.IsFalse(review.Warn);
        }

        [Test]
        public void HeaderAndAnswers()
        {
            var model = new ShrineModel { Location = "(27, 30)" };
            Assert.AreEqual("ĐỀN GHI NHỚ · (27, 30)", model.Header);
            Assert.AreEqual("ĐỀN GHI NHỚ", new ShrineModel().Header);
            Assert.AreEqual("THANK-YOU", model.Choices[ShrineModel.ContinueChoice].Glyph);
            Assert.AreEqual("GOODBYE", model.Choices[ShrineModel.QuitChoice].Glyph);
        }
    }
}
