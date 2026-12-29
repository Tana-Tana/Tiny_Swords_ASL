using System;
using NUnit.Framework;

namespace AslRecognition.Tests
{
    public class AslFrameFlowTests
    {
        [Test]
        public void AllowsUpToMaxFramesInFlight()
        {
            var f = new AslFrameFlow(2);
            Assert.IsTrue(f.TryBegin(0.0));
            Assert.IsTrue(f.CanBegin);
            Assert.IsTrue(f.TryBegin(0.1));
            Assert.IsFalse(f.CanBegin);
            Assert.IsFalse(f.TryBegin(0.2));
            Assert.AreEqual(2, f.InFlight);
        }

        [Test]
        public void Complete_FreesTheOldest()
        {
            var f = new AslFrameFlow(2);
            f.TryBegin(1.0);
            f.TryBegin(1.5);
            f.Complete();
            Assert.AreEqual(1, f.InFlight);
            Assert.AreEqual(0.5, f.OldestAgeSeconds(2.0), 1e-9);   // the 1.5 one is left
            Assert.IsTrue(f.TryBegin(2.0));
        }

        [Test]
        public void OldestAge_IsZeroWhenNothingInFlight()
        {
            var f = new AslFrameFlow(2);
            Assert.AreEqual(0.0, f.OldestAgeSeconds(5.0));
            f.TryBegin(1.0);
            Assert.AreEqual(4.0, f.OldestAgeSeconds(5.0), 1e-9);
        }

        [Test]
        public void Abort_RemovesTheNewest()
        {
            var f = new AslFrameFlow(2);
            f.TryBegin(1.0);
            f.TryBegin(2.0);
            f.Abort();
            Assert.AreEqual(1, f.InFlight);
            Assert.AreEqual(2.0, f.OldestAgeSeconds(3.0), 1e-9);   // the 1.0 one is left
        }

        [Test]
        public void CompleteAndAbortWhenEmpty_DoNothing()
        {
            var f = new AslFrameFlow(1);
            f.Complete();
            f.Abort();
            Assert.AreEqual(0, f.InFlight);
            Assert.IsTrue(f.TryBegin(0.0));
        }

        [Test]
        public void Reset_ClearsEverything()
        {
            var f = new AslFrameFlow(2);
            f.TryBegin(0.0);
            f.TryBegin(0.0);
            f.Reset();
            Assert.AreEqual(0, f.InFlight);
            Assert.IsTrue(f.CanBegin);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void InvalidMax_Throws(int max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AslFrameFlow(max));
        }
    }
}
