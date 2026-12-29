using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AslRecognition.Tests
{
    public class AslWordVerifierTests
    {
        private static readonly string[] Labels = { "HELLO", "YES", "NO", "FATHER", "NONE" };

        private static readonly AslWordsCalibration Calibration = new AslWordsCalibration(
            "NONE", 3, 64,
            new Dictionary<string, float> { ["HELLO"] = 0f, ["YES"] = 0.6f, ["NO"] = 0.3f },
            new Dictionary<string, IReadOnlyList<string>>
            {
                ["HELLO"] = new[] { "FATHER" }, ["YES"] = new[] { "NO" }, ["NO"] = Array.Empty<string>()
            });

        // Logits in Labels order: HELLO, YES, NO, FATHER, NONE.
        private static AslWordVerification Verify(string target, params float[] logits) =>
            AslWordVerifier.Verify(target, logits, Labels, Calibration);

        [Test]
        public void Accepts_TargetThatClearlyWins()
        {
            var v = Verify("HELLO", 5f, 0f, 0f, 1f, 0f);
            Assert.IsTrue(v.InTopCandidates);
            Assert.IsTrue(v.Accepted);
            // softmax over [HELLO, FATHER (confuser), NONE]
            Assert.AreEqual(Math.Exp(5) / (Math.Exp(5) + Math.Exp(1) + 1), v.Probability, 1e-4);
        }

        [Test]
        public void Rejects_TargetOutsideTop3()
        {
            var v = Verify("HELLO", 0f, 5f, 4f, 3f, 2f);
            Assert.IsFalse(v.InTopCandidates);
            Assert.IsFalse(v.Accepted);
        }

        [Test]
        public void Probability_UsesOnlyTargetConfusersAndNone()
        {
            // HELLO wins overall, but YES is in the top 3 and only competes with NO (confuser) and NONE.
            var v = Verify("YES", 9f, 2f, 1f, -5f, 0f);
            Assert.IsTrue(v.InTopCandidates);
            Assert.AreEqual(Math.Exp(2) / (Math.Exp(2) + Math.Exp(1) + 1), v.Probability, 1e-4);
            Assert.AreEqual(0.6f, v.Threshold);
            Assert.IsTrue(v.Accepted);
        }

        [Test]
        public void Threshold_RejectsWhenNoneDominates()
        {
            var v = Verify("NO", 0f, 0f, 1f, 0f, 6f);
            Assert.IsTrue(v.InTopCandidates);
            Assert.IsFalse(v.Accepted);
        }

        [Test]
        public void ZeroThreshold_OnlyNeedsTop3()
        {
            // Calibration has threshold 0 for most words: being in the top 3 is enough, even below NONE.
            var v = Verify("HELLO", 1f, 0f, 0f, 0f, 6f);
            Assert.IsTrue(v.Accepted);
        }

        [Test]
        public void MissingThreshold_UsesDefault()
        {
            var v = Verify("FATHER", 0f, 0f, 0f, 1f, 2f);
            Assert.AreEqual(AslWordVerifier.DefaultThreshold, v.Threshold);
            Assert.AreEqual(1 / (1 + Math.E), v.Probability, 1e-4);
            Assert.IsFalse(v.Accepted);
        }

        [TestCase("GOODBYE")]
        [TestCase("NONE")]
        [TestCase(null)]
        public void InvalidTarget_Throws(string target)
        {
            Assert.Throws<ArgumentException>(() => Verify(target, 0f, 0f, 0f, 0f, 0f));
        }

        private static AslWordVerification VerifyEarly(string target, params float[] logits) =>
            AslWordVerifier.VerifyEarly(target, logits, Labels, Calibration, 0.8f);

        [Test]
        public void Early_AcceptsTop1AboveMinimum()
        {
            var v = VerifyEarly("YES", 0f, 5f, 0f, 0f, 1f);
            Assert.IsTrue(v.Accepted);
            Assert.IsTrue(v.InTopCandidates);
            Assert.AreEqual(Math.Exp(5) / (Math.Exp(5) + Math.E + 3), v.Probability, 1e-4);
            Assert.AreEqual(0.8f, v.Threshold);
        }

        [Test]
        public void Early_RejectsWhenNotTop1_EvenWithZeroThreshold()
        {
            // The final rule would accept HELLO (threshold 0, in top 3); early scores must be stricter.
            var v = VerifyEarly("HELLO", 4f, 5f, 0f, 0f, 0f);
            Assert.IsFalse(v.InTopCandidates);
            Assert.IsFalse(v.Accepted);
        }

        [Test]
        public void Early_RejectsTop1BelowMinimum()
        {
            var v = VerifyEarly("YES", 0f, 1f, 0f, 0f, 0.5f);
            Assert.IsTrue(v.InTopCandidates);
            Assert.IsFalse(v.Accepted);
        }

        [Test]
        public void Early_InvalidTarget_Throws()
        {
            Assert.Throws<ArgumentException>(() => VerifyEarly("NONE", 0f, 0f, 0f, 0f, 0f));
        }

        [Test]
        public void LogitsLengthMismatch_Throws()
        {
            Assert.Throws<ArgumentException>(() => Verify("HELLO", 0f, 0f));
        }
    }
}
