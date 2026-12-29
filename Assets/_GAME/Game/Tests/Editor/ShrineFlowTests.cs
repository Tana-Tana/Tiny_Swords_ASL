using System.Collections.Generic;
using NUnit.Framework;

namespace SignQuest.Game.Tests
{
    public sealed class ShrineFlowTests
    {
        private static QuestLog Quests(PlayerProgress p)
        {
            var m06 = new QuestData { Id = "M06", Title = "Đền Ghi Nhớ", Chapter = "CHƯƠNG 1" };
            m06.Steps.Add(new QuestStepDef { Text = "Lưu ở Đền", CompleteOn = "save:den-ghi-nho" });
            var log = new QuestLog(p, new GameEvents(), new List<QuestData> { m06 });
            log.Start("M06");
            return log;
        }

        [Test]
        public void Summary_CountsLettersWordsSealsReview()
        {
            var p = new PlayerProgress(PlayerProgressTests.Catalog()) { Level = 3, Coins = 42 };
            p.Add("B");
            p.Add("C");
            p.Add("HELLO");
            p.Record("HELLO", PlayerProgressTests.Wrong("YES"));
            p.Record("HELLO", PlayerProgressTests.Wrong("YES"));
            p.Flags.Add("done:seal:an-dat");
            p.Flags.Add("done:open:ruong-tap-su");
            var s = ShrineFlow.Summary(p, Quests(p), 2, 5);
            Assert.AreEqual("M06", s.QuestId);
            Assert.AreEqual("Đền Ghi Nhớ", s.QuestTitle);
            Assert.AreEqual(2, s.Letters);
            Assert.AreEqual(1, s.Words);
            Assert.AreEqual(1, s.Seals);
            Assert.AreEqual(6, s.SealsTotal);
            Assert.AreEqual(2, s.Chests);
            Assert.AreEqual(5, s.ChestsTotal);
            Assert.AreEqual(3, s.Level);
            Assert.AreEqual(42, s.Coins);
            Assert.AreEqual(1, s.Review);
        }

        [Test]
        public void Summary_NoQuest_EmptyQuestFields()
        {
            var p = new PlayerProgress(PlayerProgressTests.Catalog());
            var s = ShrineFlow.Summary(p, new QuestLog(p, new GameEvents(), new List<QuestData>()), 0, 0);
            Assert.AreEqual("", s.QuestId);
            Assert.AreEqual("", s.QuestTitle);
            Assert.AreEqual(0, s.Letters);
        }
    }
}
