using NUnit.Framework;

namespace SignQuest.Audio.Tests
{
    public sealed class SfxGateTests
    {
        [Test]
        public void SameKey_Within60ms_Blocked()
        {
            var g = new SfxGate();
            Assert.IsTrue(g.TryPass("goblin.hurt", 1f, 0));
            Assert.IsFalse(g.TryPass("goblin.hurt", 1.05f, 1));
            Assert.IsTrue(g.TryPass("goblin.hurt", 1.07f, 1));
        }

        [Test]
        public void MaxThreePerKey()
        {
            var g = new SfxGate();
            Assert.IsFalse(g.TryPass("player.step", 5f, 3));
            Assert.IsTrue(g.TryPass("player.step", 5f, 2));
        }

        [Test]
        public void Soft_SkippedAfterOtherSfx()
        {
            var g = new SfxGate();
            g.TryPass("world.shrine", 2f, 0);
            Assert.IsFalse(g.TryPass("ui.open", 2.05f, 0));
            Assert.IsTrue(g.TryPass("ui.open", 2.2f, 0));
        }

        [Test]
        public void Soft_AlsoYieldsToSoft()
        {
            var g = new SfxGate();
            g.TryPass("ui.toast", 3f, 0);
            Assert.IsFalse(g.TryPass("ui.open", 3.05f, 0));
        }

        [Test]
        public void Hard_NotBlockedByOtherKeys()
        {
            var g = new SfxGate();
            g.TryPass("skill.charge", 4f, 0);
            Assert.IsTrue(g.TryPass("sign.ok", 4.01f, 0));
        }

        [Test]
        public void Soft_Keys()
        {
            Assert.IsTrue(SfxGate.IsSoft("ui.open"));
            Assert.IsTrue(SfxGate.IsSoft("ui.close"));
            Assert.IsTrue(SfxGate.IsSoft("ui.toast"));
            Assert.IsTrue(SfxGate.IsSoft("quest.reward"));
            Assert.IsTrue(SfxGate.IsSoft("quest.step"));
            Assert.IsFalse(SfxGate.IsSoft("ui.click"));
        }

        [Test]
        public void Soft_YieldsToHard_SubmittedLaterInSameFrame()
        {
            var g = new SfxGate();
            Assert.IsFalse(g.Submit("quest.reward", 1f, 0));
            Assert.IsTrue(g.Submit("sign.levelup", 1f, 0));
            CollectionAssert.IsEmpty(g.Flush(1f, _ => 0));
        }

        [Test]
        public void Soft_Alone_PlaysAtFlush_Once()
        {
            var g = new SfxGate();
            Assert.IsFalse(g.Submit("ui.open", 1f, 0));
            CollectionAssert.AreEqual(new[] { "ui.open" }, g.Flush(1f, _ => 0));
            CollectionAssert.IsEmpty(g.Flush(1.5f, _ => 0));
        }

        [Test]
        public void TwoSofts_SameFrame_OnlyFirstPlays()
        {
            var g = new SfxGate();
            g.Submit("ui.close", 1f, 0);
            g.Submit("ui.open", 1f, 0);
            CollectionAssert.AreEqual(new[] { "ui.close" }, g.Flush(1f, _ => 0));
        }

        [Test]
        public void QuestFinished_OnlyCompletePlays()
        {
            // QuestLog order: StepRewarded, QuestCompleted, then StepStarted of the next quest — all in one frame.
            var g = new SfxGate();
            g.Submit("quest.reward", 1f, 0);
            Assert.IsTrue(g.Submit("quest.complete", 1f, 0));
            g.Submit("quest.step", 1f, 0);
            CollectionAssert.IsEmpty(g.Flush(1f, _ => 0));
        }

        [Test]
        public void Clear_DropsPendingSofts()
        {
            var g = new SfxGate();
            g.Submit("ui.toast", 1f, 0);
            g.Clear();
            CollectionAssert.IsEmpty(g.Flush(1f, _ => 0));
        }

        [Test]
        public void Clear_ForgetsHistory()
        {
            var g = new SfxGate();
            g.TryPass("a", 1f, 0);
            g.Clear();
            Assert.IsTrue(g.TryPass("a", 1.01f, 0));
        }
    }
}
