using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SignQuest.Audio;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class SoundHooksTests
    {
        private sealed class FakeSound : ISoundOut
        {
            public readonly List<string> Calls = new List<string>();
            public void Play(string key) => Calls.Add("play:" + key);
            public void Music(string key) => Calls.Add("music:" + key);
            public void PushMusic(string key) => Calls.Add("push:" + key);
            public void PopMusic(string key) => Calls.Add("pop:" + key);
        }

        private sealed class FakeInput : ISignInput
        {
            public bool Ready => true;
            public SignLive Live { get; } = new SignLive();
            public bool FreeRecognition { get; set; }
            public object Owner => null;
            public event Action<SignAttempt> AttemptCompleted;
            public event Action LiveChanged { add { } remove { } }
            public event Action<LastSignInfo> FreeSignRecognized { add { } remove { } }
            public void Expect(object owner, SignKind kind, IReadOnlyList<string> targets) { }
            public void Release(object owner) { }
            public void Raise(SignAttempt attempt) => AttemptCompleted?.Invoke(attempt);
        }

        private static QuestData Quest(string id, string next, params (string text, string on, int exp)[] steps)
        {
            var q = new QuestData { Id = id, Chapter = "CHƯƠNG 0", Title = "Quest " + id, NextId = next };
            foreach (var (text, on, exp) in steps) q.Steps.Add(new QuestStepDef { Text = text, CompleteOn = on, RewardExp = exp });
            return q;
        }

        private PlayerProgress _p;
        private GameEvents _ev;
        private QuestLog _log;
        private FakeInput _input;
        private FakeSound _out;
        private SoundHooks _hooks;

        [SetUp]
        public void SetUp()
        {
            _p = new PlayerProgress(PlayerProgressTests.Catalog());
            _ev = new GameEvents();
            _log = new QuestLog(_p, _ev, new List<QuestData>
            {
                Quest("Q1", "Q2", ("A", "talk:a", 0), ("B", "talk:b", 100000)),
                Quest("Q2", null, ("C", "talk:c", 0)),
            });
            _input = new FakeInput();
            _out = new FakeSound();
            _hooks = new SoundHooks(new GameContext { Input = _input, Progress = _p, Events = _ev, Quests = _log }, _out);
        }

        [TearDown]
        public void TearDown() => _hooks.Dispose();

        [Test]
        public void Start_PlaysExploreMusic() => Assert.Contains("music:music.explore", _out.Calls);

        [Test]
        public void OkAttempt_PlaysSignOk()
        {
            _input.Raise(new SignAttempt { Result = AttemptResult.Ok });
            Assert.Contains("play:sign.ok", _out.Calls);
        }

        [Test]
        public void WrongAttempt_PlaysSignWrong()
        {
            _input.Raise(new SignAttempt { Result = AttemptResult.Wrong });
            Assert.Contains("play:sign.wrong", _out.Calls);
        }

        [Test]
        public void UncertainAttempt_IsSilent()
        {
            _out.Calls.Clear();
            _input.Raise(new SignAttempt { Result = AttemptResult.Uncertain });
            Assert.IsEmpty(_out.Calls);
        }

        [Test]
        public void Engaged_PushesThenPopsCombat()
        {
            _hooks.OnEngaged(true);
            _hooks.OnEngaged(true);
            _hooks.OnEngaged(false);
            Assert.AreEqual(1, _out.Calls.Count(c => c == "push:music.combat"));
            Assert.AreEqual(1, _out.Calls.Count(c => c == "pop:music.combat"));
        }

        [Test]
        public void DungeonRegion_PushesDungeon_LeavingPops()
        {
            _hooks.OnRegion("ham-d1");
            _hooks.OnRegion("tien-sanh-d1");
            _hooks.OnRegion("lang-khoi-dau");
            Assert.AreEqual(1, _out.Calls.Count(c => c == "push:music.dungeon"));
            Assert.AreEqual(1, _out.Calls.Count(c => c == "pop:music.dungeon"));
        }

        [Test]
        public void LeavingDungeonToNowhere_Pops()
        {
            _hooks.OnRegion("ham-d1");
            _hooks.OnRegion(null);
            Assert.Contains("pop:music.dungeon", _out.Calls);
        }

        [Test]
        public void EnterEvent_PlaysWorldArea()
        {
            _ev.Raise("enter:bia-lang");
            Assert.Contains("play:world.area", _out.Calls);
        }

        [Test]
        public void QuestStart_PlaysQuestStep()
        {
            _log.Start("Q1");
            Assert.Contains("play:quest.step", _out.Calls);
        }

        [Test]
        public void StepReward_PlaysNoRewardSoundAtPayTime()
        {
            // The reward sounds play when the pieces fly into the HUD (SignFxLayer), not when the step pays.
            _log.Start("Q1");
            _ev.Raise("talk:a");
            _ev.Raise("talk:b");
            CollectionAssert.DoesNotContain(_out.Calls, "play:quest.reward");
            CollectionAssert.DoesNotContain(_out.Calls, "play:sign.levelup");
        }

        [Test]
        public void QuestDone_PlaysQuestComplete()
        {
            _log.Start("Q1");
            _ev.Raise("talk:a");
            _ev.Raise("talk:b");
            Assert.Contains("play:quest.complete", _out.Calls);
        }

        [Test]
        public void Learned_PlaysSignLearned()
        {
            _p.Add("HELLO");
            Assert.Contains("play:sign.learned", _out.Calls);
        }

        [Test]
        public void Dispose_StopsAllSounds()
        {
            _hooks.Dispose();
            _out.Calls.Clear();
            _input.Raise(new SignAttempt { Result = AttemptResult.Ok });
            _ev.Raise("enter:x");
            _log.Start("Q1");
            _p.Add("YES");
            Assert.IsEmpty(_out.Calls);
        }

        [Test]
        public void Dispose_Twice_IsSafe()
        {
            _hooks.Dispose();
            Assert.DoesNotThrow(() => _hooks.Dispose());
        }
    }
}
