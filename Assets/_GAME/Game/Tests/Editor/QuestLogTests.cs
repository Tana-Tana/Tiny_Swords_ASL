using System.Collections.Generic;
using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class QuestLogTests
    {
        private static QuestData Quest(string id, string next, params (string text, string on, int exp)[] steps)
        {
            var q = new QuestData { Id = id, Chapter = "CHƯƠNG 0", Title = "Quest " + id, NextId = next };
            foreach (var (text, on, exp) in steps) q.Steps.Add(new QuestStepDef { Text = text, CompleteOn = on, RewardExp = exp });
            return q;
        }

        private static List<QuestData> Chapter() => new List<QuestData>
        {
            Quest("M01", "M02", ("Chào Bà Vú", "talk:ba-vu", 10)),
            Quest("M02", "M03", ("Chào dân làng", "talk:dan-lang-1", 0), ("Trả lời dân làng", "talk:dan-lang-2", 10)),
            Quest("M03", null, ("Mở rương", "open:ruong", 0), ("Luyện ở trạm", "station:done", 0), ("Mở Sổ", "book:open", 0)),
        };

        private PlayerProgress _p;
        private GameEvents _events;
        private QuestLog _log;

        [SetUp]
        public void SetUp()
        {
            _p = new PlayerProgress(PlayerProgressTests.Catalog());
            _events = new GameEvents();
            _log = new QuestLog(_p, _events, Chapter());
            _log.Start("M01");
        }

        [Test]
        public void Event_AdvancesOnlyCurrentStep()
        {
            _events.Raise("talk:dan-lang-2"); // a later step: ignored
            Assert.AreEqual("M01", _log.Current.Id);
            Assert.AreEqual("talk:ba-vu", _log.CurrentTarget);
            _events.Raise("talk:ba-vu");
            Assert.AreEqual("M02", _log.Current.Id);
            Assert.AreEqual("talk:dan-lang-1", _log.CurrentTarget);
            Assert.AreEqual("M02", _p.QuestId);
            Assert.AreEqual(0, _p.QuestStep);
        }

        [Test]
        public void RepeatedEvent_DoesNotSkipOrRewardTwice()
        {
            _events.Raise("talk:ba-vu");
            int exp = _p.Exp;
            _events.Raise("talk:ba-vu");
            Assert.AreEqual(exp, _p.Exp);
            Assert.AreEqual("M02", _log.Current.Id);
            Assert.AreEqual(0, _p.QuestStep);
        }

        [Test]
        public void StepReward_PaidOnceEvenIfStepIsReplayed()
        {
            _events.Raise("talk:ba-vu");
            Assert.AreEqual(10, _p.Exp);
            _log.Start("M01"); // replaying a quest (e.g. a demo jump) does not pay its steps again
            _events.Raise("talk:ba-vu");
            Assert.AreEqual(10, _p.Exp);
        }

        [Test]
        public void LastStep_StartsNextQuest_AndFiresEvents()
        {
            var completed = new List<string>();
            var started = new List<string>();
            _log.QuestCompleted += q => completed.Add(q.Id);
            _log.StepStarted += s => started.Add(s.CompleteOn);
            _events.Raise("talk:ba-vu");
            CollectionAssert.AreEqual(new[] { "M01" }, completed);
            CollectionAssert.AreEqual(new[] { "talk:dan-lang-1" }, started);
        }

        [Test]
        public void LastQuest_Finished_HasNoTarget()
        {
            foreach (var e in new[] { "talk:ba-vu", "talk:dan-lang-1", "talk:dan-lang-2", "open:ruong", "station:done", "book:open" })
                _events.Raise(e);
            Assert.AreEqual("M03", _log.Current.Id);
            Assert.IsTrue(_log.IsFinished);
            Assert.IsNull(_log.CurrentTarget);
            Assert.IsTrue(_log.Tracker().Steps.TrueForAll(s => s.State == QuestStepState.Done));
        }

        [Test]
        public void Restore_FromProgress()
        {
            _events.Raise("talk:ba-vu");
            _events.Raise("talk:dan-lang-1");
            var restored = new QuestLog(_p, new GameEvents(), Chapter());
            Assert.AreEqual("M02", restored.Current.Id);
            Assert.AreEqual("talk:dan-lang-2", restored.CurrentTarget);
        }

        [Test]
        public void Restore_FinishedQuestWithNewNext_StartsNext()
        {
            _p.QuestId = "M03";
            _p.QuestStep = 3; // finished in a build where M03 had no next quest
            var chapter = Chapter();
            chapter[2].NextId = "M04";
            chapter.Add(Quest("M04", null, ("Lên lâu đài", "open:cong-lau-dai", 0)));
            var restored = new QuestLog(_p, new GameEvents(), chapter);
            Assert.AreEqual("M04", restored.Current.Id);
            Assert.AreEqual("open:cong-lau-dai", restored.CurrentTarget);
        }

        [Test]
        public void Restore_UnknownQuest_NoCurrent()
        {
            _p.QuestId = "M99";
            var restored = new QuestLog(_p, new GameEvents(), Chapter());
            Assert.IsNull(restored.Current);
            Assert.IsNull(restored.CurrentTarget);
        }

        [Test]
        public void Tracker_MarksDoneCurrentUpcoming()
        {
            _log.Start("M03");
            _events.Raise("open:ruong");
            var t = _log.Tracker();
            Assert.AreEqual("QUEST CHÍNH · CHƯƠNG 0", t.Category);
            Assert.AreEqual("M03", t.Id);
            CollectionAssert.AreEqual(
                new[] { QuestStepState.Done, QuestStepState.Current, QuestStepState.Upcoming },
                t.Steps.ConvertAll(s => s.State));
            Assert.AreEqual("Luyện ở trạm", t.Steps[1].Text);
        }

        [Test]
        public void HasReached_ComparesQuestOrderAndStep()
        {
            _events.Raise("talk:ba-vu");
            _events.Raise("talk:dan-lang-1"); // now M02 step 1
            Assert.IsTrue(_log.HasReached("M01", 0));
            Assert.IsTrue(_log.HasReached("M02", 1));
            Assert.IsFalse(_log.HasReached("M02", 2));
            Assert.IsFalse(_log.HasReached("M03", 0));
            Assert.IsTrue(_log.HasReached(null, 0));
            Assert.IsTrue(_log.HasReached("", 0));
        }

        [Test]
        public void QuestLog_StepBeyondEnd_IsFinished()
        {
            var p = new PlayerProgress(PlayerProgressTests.Catalog()) { QuestId = "M02", QuestStep = 9 };
            var chapter = Chapter();
            chapter[1].NextId = null;
            var log = new QuestLog(p, new GameEvents(), chapter);
            Assert.IsTrue(log.IsFinished);
            Assert.IsNull(log.CurrentStep);
            Assert.IsNotNull(log.Tracker());
        }

        [Test]
        public void StepReward_RaisesStepRewarded_WithLevelUp()
        {
            _p.Exp = 95;
            QuestStepDef rewarded = null;
            bool levelled = false;
            _log.StepRewarded += (step, up) =>
            {
                rewarded = step;
                levelled = up;
            };
            _events.Raise("talk:ba-vu");
            Assert.IsNotNull(rewarded);
            Assert.AreEqual("talk:ba-vu", rewarded.CompleteOn);
            Assert.IsTrue(levelled);
            Assert.AreEqual(2, _p.Level);
        }

        [Test]
        public void StepReward_RecordsStatsBefore()
        {
            _p.Exp = 95;
            RewardStats before = default;
            _log.StepRewarded += (step, up) => before = _log.RewardBefore;
            _events.Raise("talk:ba-vu");
            Assert.AreEqual(new RewardStats(1, 95, 100, 0), before);
            Assert.AreEqual(2, _p.Level);
        }

        [Test]
        public void StepWhoseObjectIsAlreadyDone_CompletesWhenItStarts()
        {
            _p.Flags.Add("done:open:ruong"); // opened before M03 asked for it (an old save)
            _events.Raise("talk:ba-vu");
            _events.Raise("talk:dan-lang-1");
            _events.Raise("talk:dan-lang-2");
            Assert.AreEqual("M03", _log.Current.Id);
            Assert.AreEqual("station:done", _log.CurrentTarget);
        }

        [Test]
        public void Restore_StepAlreadyDone_MovesOn()
        {
            var p = new PlayerProgress(PlayerProgressTests.Catalog()) { QuestId = "M03", QuestStep = 0 };
            p.Flags.Add("done:open:ruong");
            var log = new QuestLog(p, new GameEvents(), Chapter());
            Assert.AreEqual("station:done", log.CurrentTarget);
            Assert.AreEqual(1, p.QuestStep);
        }
    }
}
