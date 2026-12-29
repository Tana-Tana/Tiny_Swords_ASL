using System.Collections.Generic;
using NUnit.Framework;

namespace SignQuest.Game.Tests
{
    public sealed class InteractableRulesTests
    {
        private PlayerProgress _p;
        private GameEvents _events;
        private QuestLog _log;

        [SetUp]
        public void SetUp()
        {
            var quests = new List<QuestData>
            {
                new QuestData { Id = "M01", NextId = "M02", Steps = { new QuestStepDef { CompleteOn = "talk:ba-vu" } } },
                new QuestData
                {
                    Id = "M02", NextId = "M03",
                    Steps = { new QuestStepDef { CompleteOn = "talk:dan-lang-1" }, new QuestStepDef { CompleteOn = "talk:dan-lang-2" } },
                },
                new QuestData { Id = "M03", Steps = { new QuestStepDef { CompleteOn = "open:ruong" } } },
            };
            _p = new PlayerProgress(PlayerProgressTests.Catalog());
            _events = new GameEvents();
            _log = new QuestLog(_p, _events, quests);
            _log.Start("M01");
        }

        [Test]
        public void Available_NoCondition_True() => Assert.IsTrue(Interactable.Available("", 0, "", _p, _log));

        [Test]
        public void Available_BeforeQuest_False() => Assert.IsFalse(Interactable.Available("M03", 0, "", _p, _log));

        [Test]
        public void Available_FromStep()
        {
            _events.Raise("talk:ba-vu");
            Assert.IsFalse(Interactable.Available("M02", 1, "", _p, _log));
            _events.Raise("talk:dan-lang-1");
            Assert.IsTrue(Interactable.Available("M02", 1, "", _p, _log));
        }

        [Test]
        public void Available_LaterQuest_True()
        {
            _events.Raise("talk:ba-vu");
            Assert.IsTrue(Interactable.Available("M01", 0, "", _p, _log));
        }

        [Test]
        public void ReplayIfDone_FlagSetButStepWaiting_RaisesEvent()
        {
            var ctx = new GameContext { Progress = _p, Events = _events, Quests = _log };
            Assert.IsFalse(Interactable.ReplayIfDone(ctx, "met:ba-vu", "talk:ba-vu"));
            Assert.AreEqual("talk:ba-vu", _log.CurrentTarget);
            _p.Flags.Add("met:ba-vu"); // e.g. saved mid thank-you, before the event
            Assert.IsTrue(Interactable.ReplayIfDone(ctx, "met:ba-vu", "talk:ba-vu"));
            Assert.AreEqual("talk:dan-lang-1", _log.CurrentTarget);
        }

        [Test]
        public void Available_HiddenByFlag()
        {
            _p.Flags.Add("defeated:goblin-1");
            Assert.IsFalse(Interactable.Available("", 0, "defeated:goblin-1", _p, _log));
            Assert.IsTrue(Interactable.Available("", 0, "defeated:goblin-2", _p, _log));
        }
    }
}
