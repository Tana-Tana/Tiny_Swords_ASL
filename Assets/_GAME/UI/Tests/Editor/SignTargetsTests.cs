using System.Collections.Generic;
using AslRecognition;
using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class SignTargetsTests
    {
        private static readonly string[] Words = { "HELLO", "YES", "NO", "THANK-YOU", "NONE" };
        private static readonly string[] Letters = { "A", "B", "C", "del", "nothing", "space" };

        [Test]
        public void KeepsModelSpelling_CaseInsensitive()
        {
            var rejected = new List<string>();
            var kept = SignTargets.Filter(SignKind.Word, new[] { "yes", " Hello ", "thank-you" }, Words, rejected);
            CollectionAssert.AreEqual(new[] { "YES", "HELLO", "THANK-YOU" }, kept);
            CollectionAssert.IsEmpty(rejected);
        }

        [Test]
        public void DropsUnknown_NoneAndSpecialLetters()
        {
            var rejected = new List<string>();
            CollectionAssert.IsEmpty(SignTargets.Filter(SignKind.Word, new[] { "DRAGON", "NONE" }, Words, rejected));
            CollectionAssert.AreEqual(new[] { "B" },
                SignTargets.Filter(SignKind.Letter, new[] { "del", "nothing", "b" }, Letters, rejected));
            CollectionAssert.AreEquivalent(new[] { "DRAGON", "NONE", "del", "nothing" }, rejected);
        }

        [Test]
        public void ReportsWhereKeptTargetsCameFrom()
        {
            // A learned choice the model does not know (HELP) before YES and NO: NO must still map to choice 2.
            var kept = new List<int>();
            CollectionAssert.AreEqual(new[] { "YES", "NO" },
                SignTargets.Filter(SignKind.Word, new[] { "HELP", "yes", "NO" }, Words, null, kept));
            CollectionAssert.AreEqual(new[] { 1, 2 }, kept);
            Assert.AreEqual(2, SignTargets.ToRequestedIndex(1, kept));
            Assert.AreEqual(-1, SignTargets.ToRequestedIndex(-1, kept));
            Assert.AreEqual(-1, SignTargets.ToRequestedIndex(5, kept));
        }

        [Test]
        public void NullOrEmpty_Dropped_NoThrow()
        {
            CollectionAssert.IsEmpty(SignTargets.Filter(SignKind.Word, null, Words, null));
            CollectionAssert.AreEqual(new[] { "NO" },
                SignTargets.Filter(SignKind.Word, new[] { null, "", "  ", "no" }, Words, null));
        }

        [Test]
        public void NoLabelsYet_KeepsTrimmed()
        {
            CollectionAssert.AreEqual(new[] { "yes", "B" },
                SignTargets.Filter(SignKind.Word, new[] { " yes ", "B", "NONE" }, null, null));
        }
    }

    public sealed class SignInputDemandTests
    {
        [Test]
        public void RunsWithOwnerOrFreeRecognition()
        {
            Assert.IsFalse(SignInputDemand.ShouldRun(false, false));
            Assert.IsTrue(SignInputDemand.ShouldRun(true, false));
            Assert.IsTrue(SignInputDemand.ShouldRun(false, true));
            Assert.IsTrue(SignInputDemand.ShouldRun(true, true));
        }

        [Test]
        public void ModeFollowsKind_FreeIsWords()
        {
            Assert.AreEqual(AslMode.Alphabet, SignInputDemand.ModeFor(true, SignKind.Letter));
            Assert.AreEqual(AslMode.Words, SignInputDemand.ModeFor(true, SignKind.Word));
            Assert.AreEqual(AslMode.Words, SignInputDemand.ModeFor(false, SignKind.Letter));
        }
    }
}
