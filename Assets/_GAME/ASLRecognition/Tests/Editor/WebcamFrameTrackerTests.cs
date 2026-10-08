using NUnit.Framework;

namespace AslRecognition.Tests
{
    public class WebcamFrameTrackerTests
    {
        [Test]
        public void NothingToSend_BeforeTheCameraUpdates()
        {
            var t = new WebcamFrameTracker();
            Assert.IsFalse(t.HasUnsentFrame);
            t.Observe(1, false);
            Assert.IsFalse(t.HasUnsentFrame);
        }

        [Test]
        public void CameraUpdate_GivesAFrameToSend()
        {
            var t = new WebcamFrameTracker();
            t.Observe(1, true);
            Assert.IsTrue(t.HasUnsentFrame);
        }

        [Test]
        public void CameraFrame_IsSentOnlyOnce()
        {
            var t = new WebcamFrameTracker();
            t.Observe(1, true);
            t.MarkSent();
            Assert.IsFalse(t.HasUnsentFrame);
            t.Observe(2, false);
            Assert.IsFalse(t.HasUnsentFrame);
        }

        [Test]
        public void ObservingTheSameUnityFrameAgain_DoesNotResend()
        {
            var t = new WebcamFrameTracker();
            t.Observe(1, true);
            t.MarkSent();
            t.Observe(1, true);   // didUpdateThisFrame stays true for the rest of Unity frame 1
            Assert.IsFalse(t.HasUnsentFrame);
        }

        [Test]
        public void UnsentFrame_WaitsUntilItCanBeSent()
        {
            // The server may be busy in the Unity frame where the camera updated.
            var t = new WebcamFrameTracker();
            t.Observe(1, true);
            t.Observe(2, false);
            t.Observe(3, false);
            Assert.IsTrue(t.HasUnsentFrame);
        }

        [Test]
        public void NextCameraUpdate_AfterSend_IsNew()
        {
            var t = new WebcamFrameTracker();
            t.Observe(1, true);
            t.MarkSent();
            t.Observe(2, false);
            t.Observe(3, true);
            Assert.IsTrue(t.HasUnsentFrame);
        }
    }
}
