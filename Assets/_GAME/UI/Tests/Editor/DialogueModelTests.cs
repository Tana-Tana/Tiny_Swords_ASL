using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class DialogueModelTests
    {
        [Test]
        public void KeyLabelCountsFromOne() => Assert.AreEqual("phím 1", DialogueModel.KeyLabel(0, true));

        [Test]
        public void UnlearnedChoiceSaysSo() => Assert.AreEqual("phím 2 · chưa học", DialogueModel.KeyLabel(1, false));

        [Test]
        public void InMemoryBookIgnoresCase()
        {
            var book = new InMemorySignBook("YES");
            Assert.IsTrue(book.Contains("yes"));
            Assert.IsFalse(book.Contains("NO"));
            book.Add("NO");
            Assert.IsTrue(book.Contains("no"));
            Assert.IsFalse(book.Contains(null));
        }
    }
}
