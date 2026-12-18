using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class GameContextTests
    {
        private sealed class FakeRewardPlayer : IRewardFxPlayer
        {
            public void Stop() { }
        }

        [SetUp]
        public void SetUpRewards() => RewardFx.Player = new FakeRewardPlayer();

        [TearDown]
        public void TearDownRewards()
        {
            RewardFx.Clear();
            RewardFx.Player = null;
        }

        private static GameContext RewardContext()
        {
            var ctx = new GameContext { Catalog = new SignCatalog(new SignData[0]) };
            ctx.Progress = new PlayerProgress(ctx.Catalog);
            return ctx;
        }

        [Test]
        public void Reward_EnqueuesBeforeAfter_AndDoneWaits()
        {
            var ctx = RewardContext();
            var before = ctx.Progress.Stats();
            bool done = false;
            ctx.Reward(10, 5, null, null, () => done = true);
            var r = RewardFx.Queue.TryStart(true);
            Assert.AreEqual(before, r.Before);
            Assert.AreEqual(ctx.Progress.Stats(), r.After);
            Assert.AreEqual(10, r.Exp);
            Assert.AreEqual(5, r.Coins);
            Assert.AreEqual(RewardOriginKind.Center, r.Origin.Kind);
            Assert.IsFalse(done);
            RewardFx.Queue.Finish();
            Assert.IsTrue(done);
        }

        [Test]
        public void Reward_HudRefreshSeesHeldNumbers_NotTheNewOnes()
        {
            var ctx = RewardContext();
            var before = ctx.Progress.Stats();
            RewardStats? shownAtRefresh = null;
            ctx.RefreshHud = () => shownAtRefresh = RewardFx.Shown;
            ctx.Reward(10, 5, null);
            Assert.AreEqual(before, shownAtRefresh);
        }

        [Test]
        public void Reward_PaysProgressAtOnce()
        {
            var ctx = RewardContext();
            int coins = ctx.Progress.Coins;
            ctx.Reward(0, 7, null);
            Assert.AreEqual(coins + 7, ctx.Progress.Coins);
        }

        [Test]
        public void ShowReward_UsesGivenOrigin()
        {
            var ctx = RewardContext();
            var before = ctx.Progress.Stats();
            ctx.Progress.Reward(5, 0);
            ctx.ShowReward(before, 5, 0, RewardOrigin.Quest);
            var r = RewardFx.Queue.TryStart(true);
            Assert.AreEqual(RewardOriginKind.Quest, r.Origin.Kind);
            Assert.AreEqual(before, r.Before);
        }

        [Test]
        public void ForcedWrong_UsesFirstConfusable()
        {
            var c = SignCatalogTests.Sign("C", SignKind.Letter);
            c.Confusables.Add(new Confusable { Glyph = "O", Note = "tròn" });
            var ctx = new GameContext { Catalog = new SignCatalog(new[] { c }) };
            Assert.AreEqual("O", ctx.ForcedAttempt("C", false).Seen);
        }

        [Test]
        public void ForcedWrong_NoConfusable_SeenIsUnsure_SoNoFakeConfusion()
        {
            var ctx = new GameContext { Catalog = new SignCatalog(new[] { SignCatalogTests.Sign("B", SignKind.Letter) }) };
            var a = ctx.ForcedAttempt("B", false);
            Assert.AreEqual("?", a.Seen);
            var p = new PlayerProgress(ctx.Catalog);
            p.Record("B", a);
            Assert.AreEqual(0, p.Get("B").Confusions.Count);
        }
    }
}
