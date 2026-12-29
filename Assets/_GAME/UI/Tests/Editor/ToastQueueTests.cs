using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class ToastQueueTests
    {
        private static ToastMessage Message(string text, float seconds = 2.5f) =>
            new ToastMessage { Text = text, Seconds = seconds };

        [Test]
        public void EmptyQueueShowsNothing()
        {
            var queue = new ToastQueue();
            Assert.IsFalse(queue.Tick(0f));
            Assert.IsNull(queue.Current);
            Assert.AreEqual(0f, queue.Alpha(0f));
        }

        [Test]
        public void ShowsMessagesOneAfterAnother()
        {
            var queue = new ToastQueue();
            queue.Enqueue(Message("a"));
            queue.Enqueue(Message("b"));

            Assert.IsTrue(queue.Tick(10f));
            Assert.AreEqual("a", queue.Current.Text);
            Assert.AreEqual(1, queue.PendingCount);

            Assert.IsFalse(queue.Tick(12.4f));
            Assert.AreEqual("a", queue.Current.Text);

            Assert.IsTrue(queue.Tick(12.5f));
            Assert.AreEqual("b", queue.Current.Text);

            Assert.IsTrue(queue.Tick(15f));
            Assert.IsNull(queue.Current);
        }

        [Test]
        public void TimerStartsWhenTheMessageIsShownNotQueued()
        {
            var queue = new ToastQueue();
            queue.Tick(0f);
            queue.Enqueue(Message("late"));
            queue.Tick(100f);
            queue.Tick(102f);
            Assert.AreEqual("late", queue.Current.Text);
        }

        [Test]
        public void FadesInHoldsAndFadesOut()
        {
            var queue = new ToastQueue();
            queue.Enqueue(Message("a", 2f));
            queue.Tick(0f);
            Assert.AreEqual(0f, queue.Alpha(0f), 1e-4f);
            Assert.AreEqual(0.5f, queue.Alpha(ToastQueue.FadeSeconds * 0.5f), 1e-4f);
            Assert.AreEqual(1f, queue.Alpha(1f), 1e-4f);
            Assert.AreEqual(0.5f, queue.Alpha(2f - ToastQueue.FadeSeconds * 0.5f), 1e-4f);
            Assert.AreEqual(0f, queue.Alpha(2f), 1e-4f);
        }

        [Test]
        public void ClearDropsCurrentAndPending()
        {
            var queue = new ToastQueue();
            queue.Enqueue(Message("a"));
            queue.Enqueue(Message("b"));
            queue.Tick(0f);
            queue.Clear();
            Assert.IsNull(queue.Current);
            Assert.AreEqual(0, queue.PendingCount);
        }

        [Test]
        public void NullIsIgnored()
        {
            var queue = new ToastQueue();
            queue.Enqueue(null);
            Assert.AreEqual(0, queue.PendingCount);
        }
    }
}
