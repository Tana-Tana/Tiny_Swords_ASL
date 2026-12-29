using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class GameplayInputTests
    {
        [SetUp]
        public void SetUp() => GameplayInput.ResetForPlayMode();

        [TearDown]
        public void TearDown() => GameplayInput.ResetForPlayMode();

        [Test]
        public void UnblockedByDefault() => Assert.IsFalse(GameplayInput.Blocked);

        [Test]
        public void StaysBlockedUntilTheLastOwnerUnblocks()
        {
            object popup = new object(), cutscene = new object();
            GameplayInput.SetBlocked(popup, true);
            GameplayInput.SetBlocked(cutscene, true);
            GameplayInput.SetBlocked(popup, false);
            Assert.IsTrue(GameplayInput.Blocked);
            GameplayInput.SetBlocked(cutscene, false);
            Assert.IsFalse(GameplayInput.Blocked);
        }

        [Test]
        public void BlockingTwiceNeedsOnlyOneUnblock()
        {
            var owner = new object();
            GameplayInput.SetBlocked(owner, true);
            GameplayInput.SetBlocked(owner, true);
            GameplayInput.SetBlocked(owner, false);
            Assert.IsFalse(GameplayInput.Blocked);
        }

        [Test]
        public void ChangedFiresOnlyOnTransitions()
        {
            int calls = 0;
            GameplayInput.BlockedChanged += _ => calls++;
            object a = new object(), b = new object();
            GameplayInput.SetBlocked(a, true);
            GameplayInput.SetBlocked(b, true);
            GameplayInput.SetBlocked(a, false);
            GameplayInput.SetBlocked(b, false);
            Assert.AreEqual(2, calls);
        }
    }
}
