using NUnit.Framework;
using UnityEngine;

namespace AslRecognition.Tests
{
    /// <summary>Calls the native JPEG codec, so it only runs in Unity's Test Runner (Tools~/EditModeTests skips it).</summary>
    [Category("NeedsUnity")]
    public class WebcamJpegTests
    {
        private const int W = 32, H = 32;
        private static readonly Color32 Red = new Color32(255, 0, 0, 255);
        private static readonly Color32 Blue = new Color32(0, 0, 255, 255);

        /// <summary>WebCamTexture.GetPixels32 order: row 0 is the bottom of the image. Bottom half red, top half blue.</summary>
        private static Color32[] RedBottomBlueTop()
        {
            var pixels = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                pixels[y * W + x] = y < H / 2 ? Red : Blue;
            return pixels;
        }

        private static (Color bottom, Color top) Decode(byte[] jpeg)
        {
            var tex = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(tex.LoadImage(jpeg), "not a valid image");
                Assert.AreEqual(W, tex.width);
                Assert.AreEqual(H, tex.height);
                // LoadImage also puts the bottom of the image in row 0.
                return (tex.GetPixel(W / 2, H / 4), tex.GetPixel(W / 2, H * 3 / 4));
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }

        private static void AssertMostly(Color c, string channel, string where)
        {
            float main = channel == "red" ? c.r : c.b, other = channel == "red" ? c.b : c.r;
            Assert.Greater(main, 0.8f, $"{where} should be {channel}, was {c}");
            Assert.Less(other, 0.2f, $"{where} should be {channel}, was {c}");
        }

        [Test]
        public void OldTexturePath_KeepsOrientation()
        {
            // Reference: what WebcamFeed did before (Texture2D upload + EncodeToJPG).
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.SetPixels32(RedBottomBlueTop());
            tex.Apply(false);
            var (bottom, top) = Decode(tex.EncodeToJPG(90));
            Object.DestroyImmediate(tex);
            AssertMostly(bottom, "red", "bottom");
            AssertMostly(top, "blue", "top");
        }

        [Test]
        public void EncodeFrame_KeepsOrientation()
        {
            var (bottom, top) = Decode(WebcamFeed.EncodeFrame(RedBottomBlueTop(), W, H, false, 90));
            AssertMostly(bottom, "red", "bottom");
            AssertMostly(top, "blue", "top");
        }

        [Test]
        public void EncodeFrame_KeepsMidTones_LikeTheOldTexturePath()
        {
            // No gamma conversion: the server must get the same pixel values as before.
            var gray = new Color32[W * H];
            for (int i = 0; i < gray.Length; i++) gray[i] = new Color32(128, 64, 192, 255);
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.SetPixels32(gray);
            tex.Apply(false);
            var (oldPixel, _) = Decode(tex.EncodeToJPG(90));
            Object.DestroyImmediate(tex);

            var (newPixel, _) = Decode(WebcamFeed.EncodeFrame(gray, W, H, false, 90));
            Assert.AreEqual(oldPixel.r, newPixel.r, 0.02f, "red");
            Assert.AreEqual(oldPixel.g, newPixel.g, 0.02f, "green");
            Assert.AreEqual(oldPixel.b, newPixel.b, 0.02f, "blue");
            Assert.AreEqual(128 / 255f, newPixel.r, 0.03f, "red vs input");
        }

        [Test]
        public void EncodeFrame_FlipsVerticallyMirroredVideo()
        {
            var (bottom, top) = Decode(WebcamFeed.EncodeFrame(RedBottomBlueTop(), W, H, true, 90));
            AssertMostly(bottom, "blue", "bottom");
            AssertMostly(top, "red", "top");
        }
    }
}
