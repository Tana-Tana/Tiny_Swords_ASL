using NUnit.Framework;
using UnityEngine;

namespace SignQuest.UI.Tests
{
    public sealed class CameraFeedLayoutTests
    {
        private const float Eps = 1e-5f;
        private static readonly Rect Mirrored = new Rect(1f, 0f, -1f, 1f);
        private static readonly Rect MirroredAndFlipped = new Rect(1f, 1f, -1f, -1f);

        private static void AssertRect(Rect expected, Rect actual)
        {
            Assert.AreEqual(expected.x, actual.x, Eps, "x");
            Assert.AreEqual(expected.y, actual.y, Eps, "y");
            Assert.AreEqual(expected.width, actual.width, Eps, "width");
            Assert.AreEqual(expected.height, actual.height, Eps, "height");
        }

        [Test]
        public void SameAspectShowsTheWholeFrame()
        {
            CameraFeedLayout.Cover(4f / 3f, new Vector2(520f, 390f), Mirrored, out var uv, out var window);
            AssertRect(Mirrored, uv);
            AssertRect(new Rect(0f, 0f, 1f, 1f), window);
        }

        [Test]
        public void WiderViewCropsTopAndBottom()
        {
            // HUD camera 288×200 (1.44) from a 4:3 (1.33) webcam: keeps the full width, 0.926 of the height.
            CameraFeedLayout.Cover(4f / 3f, new Vector2(288f, 200f), Mirrored, out var uv, out var window);
            float visible = (4f / 3f) / 1.44f;
            float margin = (1f - visible) / 2f;
            AssertRect(new Rect(0f, margin, 1f, visible), window);
            AssertRect(new Rect(1f, margin, -1f, visible), uv);
        }

        [Test]
        public void TallerViewCropsTheSides()
        {
            // Dialogue camera 312×290 (1.08) from 4:3: keeps the full height, 0.807 of the width.
            CameraFeedLayout.Cover(4f / 3f, new Vector2(312f, 290f), Mirrored, out var uv, out var window);
            float visible = (312f / 290f) / (4f / 3f);
            float margin = (1f - visible) / 2f;
            AssertRect(new Rect(margin, 0f, visible, 1f), window);
            AssertRect(new Rect(1f - margin, 0f, -visible, 1f), uv);
        }

        [Test]
        public void CropStaysCenteredWhenTheFrameIsFlipped()
        {
            CameraFeedLayout.Cover(4f / 3f, new Vector2(288f, 200f), MirroredAndFlipped, out var uv, out _);
            float visible = (4f / 3f) / 1.44f;
            float margin = (1f - visible) / 2f;
            AssertRect(new Rect(1f, 1f - margin, -1f, -visible), uv);
        }

        [Test]
        public void ZeroSizedViewShowsTheWholeFrame()
        {
            CameraFeedLayout.Cover(4f / 3f, Vector2.zero, Mirrored, out var uv, out var window);
            AssertRect(Mirrored, uv);
            AssertRect(new Rect(0f, 0f, 1f, 1f), window);
        }

        [Test]
        public void LandmarkMapsIntoTheVisibleWindow()
        {
            var rect = new Rect(-100f, -50f, 200f, 100f); // pivot at the center
            var window = new Rect(0.25f, 0f, 0.5f, 1f);
            // Top-left corner of the visible part → top-left of the rect.
            Assert.AreEqual(new Vector2(-100f, 50f), CameraFeedLayout.ToLocal(new Vector2(0.25f, 0f), window, rect));
            // Center of the frame → center of the rect.
            Assert.AreEqual(new Vector2(0f, 0f), CameraFeedLayout.ToLocal(new Vector2(0.5f, 0.5f), window, rect));
            // Bottom-right of the visible part → bottom-right of the rect.
            Assert.AreEqual(new Vector2(100f, -50f), CameraFeedLayout.ToLocal(new Vector2(0.75f, 1f), window, rect));
        }
    }
}
