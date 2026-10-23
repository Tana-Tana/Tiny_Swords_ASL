using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class ScreenStackTests
    {
        private sealed class Screen
        {
        }

        [Test]
        public void TopIsTheLastOpened()
        {
            var stack = new ScreenStack<Screen>();
            var a = new Screen();
            var b = new Screen();
            Assert.IsTrue(stack.Push(a));
            Assert.IsTrue(stack.Push(b));
            Assert.AreSame(b, stack.Top);
            Assert.AreEqual(2, stack.Count);
        }

        [Test]
        public void ReopeningMovesToTopWithoutDuplicating()
        {
            var stack = new ScreenStack<Screen>();
            var a = new Screen();
            var b = new Screen();
            stack.Push(a);
            stack.Push(b);
            Assert.IsFalse(stack.Push(a));
            Assert.AreSame(a, stack.Top);
            Assert.AreEqual(2, stack.Count);
        }

        [Test]
        public void RemovingTheTopRevealsThePreviousOne()
        {
            var stack = new ScreenStack<Screen>();
            var a = new Screen();
            var b = new Screen();
            stack.Push(a);
            stack.Push(b);
            Assert.IsTrue(stack.Remove(b));
            Assert.AreSame(a, stack.Top);
        }

        [Test]
        public void RemovingFromTheMiddleKeepsTheTop()
        {
            var stack = new ScreenStack<Screen>();
            var a = new Screen();
            var b = new Screen();
            stack.Push(a);
            stack.Push(b);
            Assert.IsTrue(stack.Remove(a));
            Assert.AreSame(b, stack.Top);
            Assert.IsFalse(stack.Remove(a));
        }

        [Test]
        public void EmptyStackHasNoTop()
        {
            var stack = new ScreenStack<Screen>();
            Assert.IsNull(stack.Top);
            Assert.AreEqual(0, stack.Count);
        }
    }
}
