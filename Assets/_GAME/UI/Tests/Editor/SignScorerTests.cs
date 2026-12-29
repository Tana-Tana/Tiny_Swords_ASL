using NUnit.Framework;
using UnityEngine;

namespace SignQuest.UI.Tests
{
    public sealed class SignScorerTests
    {
        private static readonly SignInputTuning Tuning = new SignInputTuning();

        [Test]
        public void Correct_AlwaysAtLeastPass()
        {
            Assert.AreEqual(60, SignScorer.Score(true, 0f, 0f, 0f, 0f, Tuning).Score);
        }

        [Test]
        public void Correct_PerfectNeedsQualityThreeQuarters()
        {
            Assert.AreEqual(90, SignScorer.Score(true, 0.75f, 0.75f, 0.75f, 0f, Tuning).Score);
            Assert.AreEqual(100, SignScorer.Score(true, 1f, 1f, 1f, 0f, Tuning).Score);
        }

        [Test]
        public void Wrong_NeverReachesPass()
        {
            Assert.AreEqual(59, SignScorer.Score(false, 1f, 1f, 1f, 1f, Tuning).Score);
            Assert.AreEqual(0, SignScorer.Score(false, 1f, 1f, 1f, 0f, Tuning).Score);
        }

        [Test]
        public void Score_KeepsPartsClamped()
        {
            var result = SignScorer.Score(true, 1.4f, -0.2f, 0.5f, 0f, Tuning);
            Assert.AreEqual(1f, result.Confidence);
            Assert.AreEqual(0f, result.Stability);
            Assert.AreEqual(0.5f, result.Speed);
        }

        [Test]
        public void Round_AwayFromZero()
        {
            Assert.AreEqual(81, SignScorer.Round(80.5f));
            Assert.AreEqual(60, SignScorer.Round(59.5f));
        }

        [TestCase(0.8f, 0f)]
        [TestCase(0.9f, 0.5f)]
        [TestCase(1f, 1f)]
        [TestCase(0.5f, 0f)]
        public void LetterConfidence_Scales(float mean, float expected)
        {
            Assert.AreEqual(expected, SignScorer.LetterConfidence(mean, Tuning), 1e-4f);
        }

        [Test]
        public void WordConfidence_ZeroThresholdIsProbability()
        {
            var v = new AslRecognition.AslWordVerification(true, true, 0.7f, 0f);
            Assert.AreEqual(0.7f, SignScorer.WordConfidence(v), 1e-4f);
        }

        [Test]
        public void WordConfidence_ScalesAboveThreshold()
        {
            Assert.AreEqual(0.5f, SignScorer.WordConfidence(new AslRecognition.AslWordVerification(true, true, 0.75f, 0.5f)), 1e-4f);
            Assert.AreEqual(1f, SignScorer.WordConfidence(new AslRecognition.AslWordVerification(true, true, 1f, 1f)), 1e-4f);
        }

        [TestCase(0.5f, 1f)]
        [TestCase(2.5f, 0.5f)]
        [TestCase(5f, 0f)]
        public void LetterSpeed_Linear(float seconds, float expected)
        {
            Assert.AreEqual(expected, SignScorer.LetterSpeed(seconds, Tuning), 1e-4f);
        }

        [TestCase(10, 1f)]
        [TestCase(42, 0.5f)]
        [TestCase(80, 0f)]
        public void WordSpeed_Linear(int frames, float expected)
        {
            Assert.AreEqual(expected, SignScorer.WordSpeed(frames, Tuning), 1e-4f);
        }

        [Test]
        public void HandJitter_StillHandIsZero_AndScalesWithHandSize()
        {
            var hand = Hand(0.1f);
            Assert.AreEqual(0f, SignScorer.HandJitter(hand, Hand(0.1f)), 1e-6f);

            // Every point moved by 0.01 on a hand 0.1 tall → 10% of the hand size.
            var moved = Hand(0.1f, 0.01f);
            Assert.AreEqual(0.1f, SignScorer.HandJitter(hand, moved), 1e-4f);
            // Same move on a hand twice as big is half the jitter.
            Assert.AreEqual(0.05f, SignScorer.HandJitter(Hand(0.2f), Hand(0.2f, 0.01f)), 1e-4f);
        }

        [Test]
        public void HandJitter_MissingPoints_IsZero()
        {
            Assert.AreEqual(0f, SignScorer.HandJitter(null, Hand(0.1f)));
            Assert.AreEqual(0f, SignScorer.HandJitter(new Vector2[3], Hand(0.1f)));
        }

        [Test]
        public void Stability_FromJitter()
        {
            Assert.AreEqual(1f, SignScorer.Stability(0f, Tuning), 1e-4f);
            Assert.AreEqual(0.5f, SignScorer.Stability(0.025f, Tuning), 1e-4f);
            Assert.AreEqual(0f, SignScorer.Stability(0.2f, Tuning), 1e-4f);
        }

        [Test]
        public void FreeScore_FloorIs60_CertainIs100()
        {
            Assert.AreEqual(60, SignScorer.FreeScore(0.5f, Tuning));
            Assert.AreEqual(80, SignScorer.FreeScore(0.75f, Tuning));
            Assert.AreEqual(100, SignScorer.FreeScore(1f, Tuning));
        }

        // 21 points: wrist at (0.5, 0.8), middle-finger base (9) `size` above it, others on a line; `offset` shifts x.
        internal static Vector2[] Hand(float size, float offset = 0f)
        {
            var points = new Vector2[21];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector2(0.5f + offset, 0.8f - size * i / 9f);
            return points;
        }
    }
}
