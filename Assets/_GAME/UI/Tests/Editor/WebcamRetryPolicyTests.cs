using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class WebcamRetryPolicyTests
    {
        [Test]
        public void CameraError_RetriesAfterTheDelay()
        {
            var p = new WebcamRetryPolicy(delaySeconds: 1.5f, maxAttempts: 3);
            Assert.IsFalse(p.ShouldRetry(cameraError: true, wanted: true, now: 10f));
            Assert.IsFalse(p.ShouldRetry(true, true, 11f));
            Assert.IsTrue(p.ShouldRetry(true, true, 11.5f));
        }

        [Test]
        public void CameraError_GivesUpAfterMaxAttempts()
        {
            var p = new WebcamRetryPolicy(1f, 2);
            p.ShouldRetry(true, true, 0f);
            Assert.IsTrue(p.ShouldRetry(true, true, 1f));
            Assert.IsTrue(p.ShouldRetry(true, true, 2f));
            Assert.IsFalse(p.ShouldRetry(true, true, 3f));
            Assert.IsFalse(p.ShouldRetry(true, true, 100f));
        }

        [Test]
        public void WebcamBackAgain_ResetsTheAttempts()
        {
            var p = new WebcamRetryPolicy(1f, 1);
            p.ShouldRetry(true, true, 0f);
            Assert.IsTrue(p.ShouldRetry(true, true, 1f));
            Assert.IsFalse(p.ShouldRetry(false, true, 2f));
            p.ShouldRetry(true, true, 3f);
            Assert.IsTrue(p.ShouldRetry(true, true, 4f));
        }

        [Test]
        public void NotWanted_NeverRetries()
        {
            var p = new WebcamRetryPolicy(1f, 3);
            p.ShouldRetry(true, false, 0f);
            Assert.IsFalse(p.ShouldRetry(true, false, 5f));
        }
    }

    public sealed class ChoiceKeysTests
    {
        [Test]
        public void Digit_PicksItsChoice()
        {
            Assert.AreEqual(0, ChoiceKeys.Index(modifierHeld: false, digit1: true, digit2: false, digit3: false));
            Assert.AreEqual(2, ChoiceKeys.Index(false, false, false, true));
            Assert.AreEqual(-1, ChoiceKeys.Index(false, false, false, false));
        }

        [Test]
        public void WithCtrlOrAlt_IsNotAnAnswer()
        {
            // Ctrl+1…9 is the demo's scene jump: it must not also answer the popup.
            Assert.AreEqual(-1, ChoiceKeys.Index(modifierHeld: true, digit1: true, digit2: false, digit3: false));
        }
    }
}
