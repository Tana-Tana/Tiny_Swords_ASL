using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class NewAreaModelTests
    {
        private const float Duration = 4.7f;
        private const float Fade = 0.35f;

        [Test]
        public void FadesInHoldsAndFadesOut()
        {
            Assert.AreEqual(0f, NewAreaModel.Alpha(0f, Duration, Fade));
            Assert.AreEqual(0.5f, NewAreaModel.Alpha(Fade / 2f, Duration, Fade), 1e-4f);
            Assert.AreEqual(1f, NewAreaModel.Alpha(2f, Duration, Fade));
            Assert.AreEqual(0.5f, NewAreaModel.Alpha(Duration - Fade / 2f, Duration, Fade), 1e-4f);
            Assert.AreEqual(0f, NewAreaModel.Alpha(Duration, Duration, Fade));
        }

        [Test]
        public void EnterJumpsToTheFadeOutWithoutAPop()
        {
            float to = NewAreaModel.SkipTo(2f, Duration, Fade);
            Assert.AreEqual(Duration - Fade, to, 1e-4f);

            // Half faded in: continues from the same opacity, now going down.
            float early = NewAreaModel.SkipTo(Fade / 2f, Duration, Fade);
            Assert.AreEqual(0.5f, NewAreaModel.Alpha(early, Duration, Fade), 1e-4f);

            // Already fading out: no change.
            float late = Duration - 0.1f;
            Assert.AreEqual(late, NewAreaModel.SkipTo(late, Duration, Fade), 1e-4f);
        }

        [Test]
        public void HudCornersFollowTheLargestRequest()
        {
            object banner = new object(), other = new object();
            HudCorners.Set(banner, 0.4f);
            HudCorners.Set(other, 0.9f);
            Assert.AreEqual(0.9f, HudCorners.Amount, 1e-4f);
            HudCorners.Set(other, 0f);
            Assert.AreEqual(0.4f, HudCorners.Amount, 1e-4f);
            HudCorners.Set(banner, 3f);
            Assert.AreEqual(1f, HudCorners.Amount, 1e-4f);
            HudCorners.Set(banner, 0f);
            Assert.AreEqual(0f, HudCorners.Amount);
        }

        [Test]
        public void HideHintShowsTheSeconds()
        {
            Assert.AreEqual("Tự ẩn sau 4 s · Enter để đóng", new NewAreaModel().HideHint);
            Assert.AreEqual("Tự ẩn sau 2,5 s · Enter để đóng", new NewAreaModel { Seconds = 2.5f }.HideHint);
        }
    }
}
