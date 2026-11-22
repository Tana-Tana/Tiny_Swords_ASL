using NUnit.Framework;

namespace AslRecognition.Tests
{
    public class UnityFrameRateCapTests
    {
        [Test]
        public void CapZero_LeavesTheFrameRateAlone()
        {
            Assert.IsFalse(UnityFrameRateCap.Decide(0, 0, 144).Apply);
        }

        [Test]
        public void VSyncAt60Hz_AlreadyWithinTheCap_IsKept()
        {
            Assert.IsFalse(UnityFrameRateCap.Decide(60, 1, 60).Apply);
            Assert.IsFalse(UnityFrameRateCap.Decide(60, 1, 59.94).Apply);
        }

        [Test]
        public void VSyncEveryOtherFrameAt120Hz_IsKept()
        {
            Assert.IsFalse(UnityFrameRateCap.Decide(60, 2, 120).Apply);
        }

        [Test]
        public void VSyncAt144Hz_IsReplacedByTheCap()
        {
            var d = UnityFrameRateCap.Decide(60, 1, 144);
            Assert.IsTrue(d.Apply);
            Assert.AreEqual(0, d.VSyncCount);
            Assert.AreEqual(60, d.TargetFrameRate);
        }

        [Test]
        public void NoVSync_IsCapped()
        {
            var d = UnityFrameRateCap.Decide(60, 0, 60);
            Assert.IsTrue(d.Apply);
            Assert.AreEqual(60, d.TargetFrameRate);
        }

        [Test]
        public void VSyncWithUnknownRefreshRate_IsCapped()
        {
            Assert.IsTrue(UnityFrameRateCap.Decide(60, 1, 0).Apply);
        }
    }
}
