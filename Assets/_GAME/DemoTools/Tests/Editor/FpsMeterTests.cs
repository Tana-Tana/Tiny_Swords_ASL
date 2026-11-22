using NUnit.Framework;

namespace SignQuest.Game.DemoTools.Tests
{
    public sealed class FpsMeterTests
    {
        [Test]
        public void NoReportBeforeWindow()
        {
            var m = new FpsMeter(1f);
            for (int i = 0; i < 10; i++) Assert.IsFalse(m.Add(0.05f));
        }

        [Test]
        public void Window_At20fps_Average20()
        {
            var m = new FpsMeter(1f);
            for (int i = 0; i < 19; i++) Assert.IsFalse(m.Add(0.05f));
            Assert.IsTrue(m.Add(0.05f));
            Assert.AreEqual(20f, m.Average, 0.01f);
            Assert.AreEqual(20f, m.Min, 0.01f);
        }

        [Test]
        public void Min_IsSlowestFrame()
        {
            var m = new FpsMeter(1.2f);
            Assert.IsFalse(m.Add(0f)); // ignored
            for (int i = 0; i < 19; i++) m.Add(0.05f);
            Assert.IsTrue(m.Add(0.25f));
            Assert.AreEqual(4f, m.Min, 0.01f);
            Assert.AreEqual(20f / 1.2f, m.Average, 0.01f);
        }
    }
}
