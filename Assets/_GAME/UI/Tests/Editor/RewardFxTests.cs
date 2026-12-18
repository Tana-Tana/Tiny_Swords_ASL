using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SignQuest.Audio;
using UnityEngine;

namespace SignQuest.UI.Tests
{
    public sealed class RewardFxTests
    {
        private static RewardStats S(int level, int exp, int expMax, int coins) => new RewardStats(level, exp, expMax, coins);

        private static RewardFxRequest Req(int exp, int coins, RewardStats before, RewardStats after, Action done) =>
            new RewardFxRequest { Exp = exp, Coins = coins, Before = before, After = after, Origin = RewardOrigin.Center, Done = done };

        private sealed class FakePlayer : IRewardFxPlayer
        {
            public int Stops;
            public void Stop() => Stops++;
        }

        private sealed class FakeHud : IRewardHud
        {
            public bool Visible { get; set; }
            public RectTransform CoinAnchor => null;
            public RectTransform ExpAnchor => null;
            public RectTransform LevelAnchor => null;
            public RectTransform QuestAnchor => null;
            public void ShowStats(RewardStats s) { }
        }

        [TearDown]
        public void Reset()
        {
            RewardFx.Clear();
            RewardFx.Player = null;
            RewardFx.Hud = null;
        }

        [Test]
        public void Give_NoPlayer_DoneAtOnce()
        {
            int n = 0;
            RewardFx.Give(Req(10, 5, S(1, 0, 100, 0), S(1, 10, 100, 5), () => n++));
            Assert.AreEqual(1, n);
            Assert.IsNull(RewardFx.Shown);
        }

        [Test]
        public void Give_Empty_DoneAtOnce_NotQueued()
        {
            RewardFx.Player = new FakePlayer();
            int n = 0;
            RewardFx.Give(Req(0, 0, S(1, 0, 100, 0), S(1, 0, 100, 0), () => n++));
            Assert.AreEqual(1, n);
            Assert.AreEqual(0, RewardFx.Queue.Pending);
            Assert.IsNull(RewardFx.Shown);
        }

        [Test]
        public void Queue_ShownIsFirstPendingBefore()
        {
            var q = new RewardQueue();
            q.Enqueue(Req(10, 5, S(1, 0, 100, 0), S(1, 10, 100, 5), null));
            q.Enqueue(Req(10, 5, S(1, 10, 100, 5), S(1, 20, 100, 10), null));
            Assert.AreEqual(S(1, 0, 100, 0), q.Shown);
        }

        [Test]
        public void Queue_WaitsUntilCanStart()
        {
            var q = new RewardQueue();
            q.Enqueue(Req(10, 5, S(1, 0, 100, 0), S(1, 10, 100, 5), null));
            Assert.IsNull(q.TryStart(false));
            Assert.IsNotNull(q.TryStart(true));
            Assert.IsNull(q.TryStart(true), "one item at a time");
        }

        [Test]
        public void Queue_FinishCallsDoneOnce_AndMovesShownToNext()
        {
            var q = new RewardQueue();
            int a = 0;
            q.Enqueue(Req(10, 5, S(1, 0, 100, 0), S(1, 10, 100, 5), () => a++));
            q.Enqueue(Req(10, 5, S(1, 10, 100, 5), S(1, 20, 100, 10), null));
            q.TryStart(true);
            q.Finish();
            q.Finish();
            Assert.AreEqual(1, a);
            Assert.AreEqual(S(1, 10, 100, 5), q.Shown);
        }

        [Test]
        public void Queue_ShownNullWhenDrained()
        {
            var q = new RewardQueue();
            q.Enqueue(Req(10, 5, S(1, 0, 100, 0), S(1, 10, 100, 5), null));
            q.TryStart(true);
            q.SetShown(S(1, 5, 100, 2));
            Assert.AreEqual(S(1, 5, 100, 2), q.Shown);
            q.Finish();
            Assert.IsNull(q.Shown);
        }

        [Test]
        public void Queue_Clear_CallsEveryDoneOnce()
        {
            var q = new RewardQueue();
            var log = new List<int>();
            q.Enqueue(Req(1, 0, S(1, 0, 100, 0), S(1, 1, 100, 0), () => log.Add(1)));
            q.Enqueue(Req(1, 0, S(1, 1, 100, 0), S(1, 2, 100, 0), () => log.Add(2)));
            q.TryStart(true);
            q.Clear();
            q.Clear();
            CollectionAssert.AreEqual(new[] { 1, 2 }, log);
            Assert.IsNull(q.Shown);
            Assert.IsNull(q.Current);
            Assert.AreEqual(0, q.Pending);
        }

        [Test]
        public void CanStart_NeedsVisibleHudAndNoHold()
        {
            var hud = new FakeHud { Visible = true };
            RewardFx.Hud = hud;
            Assert.IsTrue(RewardFx.CanStart);
            var owner = new object();
            RewardFx.Hold(owner);
            Assert.IsFalse(RewardFx.CanStart);
            RewardFx.Release(owner);
            hud.Visible = false;
            Assert.IsFalse(RewardFx.CanStart);
            RewardFx.Hud = null;
            Assert.IsFalse(RewardFx.CanStart);
        }

        [Test]
        public void Hold_ReleasedByOwner_AndResetBetweenSessions()
        {
            var a = new object();
            var b = new object();
            RewardFx.Hold(a);
            RewardFx.Hold(b);
            RewardFx.Release(a);
            Assert.IsTrue(RewardFx.Held);
            RewardFx.Clear();
            Assert.IsFalse(RewardFx.Held);
        }

        [Test]
        public void Clear_StopsPlayer()
        {
            var p = new FakePlayer();
            RewardFx.Player = p;
            RewardFx.Clear();
            Assert.AreEqual(1, p.Stops);
        }

        [Test]
        public void Split_Counts()
        {
            Assert.AreEqual(3, RewardSplit.CoinPieces(2, 3, 12));
            Assert.AreEqual(12, RewardSplit.CoinPieces(40, 3, 12));
            Assert.AreEqual(3, RewardSplit.ExpPieces(10, 5, 3, 10));
            Assert.AreEqual(10, RewardSplit.ExpPieces(200, 5, 3, 10));
        }

        [Test]
        public void Split_ZeroAmount_NoPieces()
        {
            Assert.AreEqual(0, RewardSplit.CoinPieces(0, 3, 12));
            Assert.AreEqual(0, RewardSplit.ExpPieces(0, 5, 3, 10));
            CollectionAssert.IsEmpty(RewardSplit.Values(0, 0));
        }

        [Test]
        public void Split_ValuesSumExactly()
        {
            CollectionAssert.AreEqual(new[] { 1, 1, 0 }, RewardSplit.Values(2, 3));
            CollectionAssert.AreEqual(new[] { 4, 3, 3 }, RewardSplit.Values(10, 3));
            Assert.AreEqual(37, RewardSplit.Values(37, 10).Sum());
        }

        [Test]
        public void ExpFill_SameLevel() =>
            Assert.AreEqual(S(1, 25, 100, 7), ExpFill.At(S(1, 20, 100, 5), S(1, 30, 100, 10), 5, 2));

        [Test]
        public void ExpFill_ExactFill_LevelsUp() =>
            Assert.AreEqual(S(2, 0, 150, 0), ExpFill.At(S(1, 90, 100, 0), S(2, 0, 150, 0), 10, 0));

        [Test]
        public void ExpFill_MultiLevel_EndsOnAfter()
        {
            var b = S(1, 90, 100, 0);
            var a = S(3, 20, 200, 0);
            // 10 → lv 2 (max 150), 150 more → lv 3 (max 200), 20 left.
            Assert.AreEqual(a, ExpFill.At(b, a, 180, 0));
            Assert.AreEqual(S(2, 50, 150, 0), ExpFill.At(b, a, 60, 0));
        }

        [Test]
        public void Texts_RewardCopy()
        {
            var t = new SignFxTexts();
            Assert.AreEqual("+5 COIN", t.Coin(5));
            Assert.AreEqual("+10 EXP", t.ExpText(10));
            Assert.AreEqual("LÊN CẤP 3!", t.Level(3));
        }

        [Test]
        public void SoundKeys_RewardGroup()
        {
            foreach (var k in new[] { "chest.burst", "reward.coin", "reward.exp" })
                Assert.AreEqual("Phần thưởng", SoundKeys.Find(k)?.Group, k);
        }
    }
}
