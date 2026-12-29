using NUnit.Framework;

namespace SignQuest.Audio.Tests
{
    public sealed class MusicStackTests
    {
        [Test]
        public void Reset_SetsTop()
        {
            var s = new MusicStack();
            Assert.IsTrue(s.Reset("music.explore"));
            Assert.AreEqual("music.explore", s.Top);
        }

        [Test]
        public void Empty_TopIsNull() => Assert.IsNull(new MusicStack().Top);

        [Test]
        public void PushPop_ReturnsToBase()
        {
            var s = new MusicStack();
            s.Reset("a");
            Assert.IsTrue(s.Push("b"));
            Assert.IsTrue(s.Pop("b"));
            Assert.AreEqual("a", s.Top);
        }

        [Test]
        public void Pop_OutOfOrder_KeepsTop()
        {
            var s = new MusicStack();
            s.Reset("a");
            s.Push("dungeon");
            s.Push("combat");
            Assert.IsFalse(s.Pop("dungeon"));
            Assert.AreEqual("combat", s.Top);
            s.Pop("combat");
            Assert.AreEqual("a", s.Top);
        }

        [Test]
        public void Pop_Missing_NoChange()
        {
            var s = new MusicStack();
            s.Reset("a");
            Assert.IsFalse(s.Pop("x"));
            Assert.AreEqual("a", s.Top);
        }

        [Test]
        public void Push_SameAsTop_NoChange()
        {
            var s = new MusicStack();
            s.Reset("a");
            Assert.IsFalse(s.Push("a"));
            s.Pop("a");
            Assert.AreEqual("a", s.Top);
        }

        [Test]
        public void Reset_DropsPushedLayers()
        {
            var s = new MusicStack();
            s.Reset("a");
            s.Push("b");
            Assert.IsTrue(s.Reset("a"));
            Assert.IsFalse(s.Pop("b"));
            Assert.AreEqual("a", s.Top);
        }

        [Test]
        public void Top_IsEmptyKeyEvenIfLowerHasOne()
        {
            var s = new MusicStack();
            s.Reset("music.explore");
            s.Push("music.combat");
            Assert.AreEqual("music.combat", s.Top);
        }
    }
}
