using System.Collections.Generic;
using NUnit.Framework;

namespace AslRecognition.Tests
{
    public class SignStabilizerTests
    {
        private static SignStabilizer Create(int stableFrames = 3, float minConfidence = 0.8f) =>
            new SignStabilizer(new StabilizerSettings
            {
                minConfidence = minConfidence,
                stableFrames = stableFrames,
                ignoredLabels = new[] { "nothing" }
            });

        /// <summary>Pushes (label, confidence, handPresent) frames; returns emitted labels in order.</summary>
        private static List<string> Feed(SignStabilizer s, params (string label, float conf, bool hand)[] frames)
        {
            var emitted = new List<string>();
            foreach (var f in frames)
                if (s.Push(f.label, f.conf, f.hand, out var label, out _))
                    emitted.Add(label);
            return emitted;
        }

        private static (string, float, bool)[] Repeat(string label, int count, float conf = 0.9f, bool hand = true)
        {
            var frames = new (string, float, bool)[count];
            for (int i = 0; i < count; i++) frames[i] = (label, conf, hand);
            return frames;
        }

        private static (string, float, bool)[] Concat(params (string, float, bool)[][] parts)
        {
            var all = new List<(string, float, bool)>();
            foreach (var p in parts) all.AddRange(p);
            return all.ToArray();
        }

        [Test]
        public void EmitsOnExactlyTheStableFrame()
        {
            var s = Create();
            Assert.IsFalse(s.Push("A", 0.9f, true, out _, out _));
            Assert.IsFalse(s.Push("A", 0.9f, true, out _, out _));
            Assert.IsTrue(s.Push("A", 0.9f, true, out var label, out var conf));
            Assert.AreEqual("A", label);
            Assert.AreEqual(0.9f, conf, 1e-5f);
        }

        [Test]
        public void AverageConfidenceOverRun()
        {
            var s = Create();
            s.Push("A", 0.8f, true, out _, out _);
            s.Push("A", 0.9f, true, out _, out _);
            Assert.IsTrue(s.Push("A", 1.0f, true, out _, out var conf));
            Assert.AreEqual(0.9f, conf, 1e-5f);
        }

        [Test]
        public void BelowConfidenceNeverEmits() =>
            CollectionAssert.IsEmpty(Feed(Create(), Repeat("A", 10, conf: 0.5f)));

        [Test]
        public void IgnoredLabelNeverEmits() =>
            CollectionAssert.IsEmpty(Feed(Create(), Repeat("nothing", 10, conf: 1f)));

        [Test]
        public void NoHandNeverEmits() =>
            CollectionAssert.IsEmpty(Feed(Create(), Repeat("A", 10, hand: false)));

        [Test]
        public void NullLabelNeverEmits() =>
            CollectionAssert.IsEmpty(Feed(Create(), Repeat(null, 10)));

        [Test]
        public void HeldSignEmitsOnce() =>
            CollectionAssert.AreEqual(new[] { "A" }, Feed(Create(), Repeat("A", 20)));

        [Test]
        public void LoweringHandAllowsSameSignAgain() =>
            CollectionAssert.AreEqual(new[] { "A", "A" },
                Feed(Create(), Concat(Repeat("A", 3), Repeat("A", 1, hand: false), Repeat("A", 3))));

        [Test]
        public void DifferentStableSignUnlocks() =>
            CollectionAssert.AreEqual(new[] { "A", "B", "A" },
                Feed(Create(), Concat(Repeat("A", 3), Repeat("B", 3), Repeat("A", 3))));

        [Test]
        public void SingleFrameFlickerResetsCount() =>
            CollectionAssert.IsEmpty(Feed(Create(), Concat(Repeat("A", 2), Repeat("B", 1), Repeat("A", 2))));

        [Test]
        public void ResetClearsProgressAndLock()
        {
            var s = Create();
            Feed(s, Repeat("A", 3));
            s.Reset();
            CollectionAssert.IsEmpty(Feed(s, Repeat("A", 2)));
            CollectionAssert.AreEqual(new[] { "A" }, Feed(s, Repeat("A", 1)));
        }

        [Test]
        public void Defaults()
        {
            var a = StabilizerSettings.AlphabetDefaults();
            Assert.AreEqual(0.8f, a.minConfidence);
            Assert.AreEqual(8, a.stableFrames);
            CollectionAssert.AreEqual(new[] { "nothing" }, a.ignoredLabels);
            var w = StabilizerSettings.WordsDefaults();
            Assert.AreEqual(0.6f, w.minConfidence);
            Assert.AreEqual(6, w.stableFrames);
            CollectionAssert.IsEmpty(w.ignoredLabels);
        }
    }
}
