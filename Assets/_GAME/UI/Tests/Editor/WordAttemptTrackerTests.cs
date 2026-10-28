using System;
using System.Collections.Generic;
using System.Linq;
using AslRecognition;
using NUnit.Framework;
using UnityEngine;

namespace SignQuest.UI.Tests
{
    public sealed class WordAttemptTrackerTests
    {
        private static readonly string[] Labels = { "YES", "NO", "HELLO", "NONE" };
        private static readonly AslWordsCalibration Calibration = new AslWordsCalibration("NONE", 1, 64,
            new Dictionary<string, float> { ["YES"] = 0f, ["NO"] = 0.3f, ["HELLO"] = 0f },
            new Dictionary<string, IReadOnlyList<string>>());

        private WordAttemptTracker _tracker;
        private int _frame;

        [SetUp]
        public void SetUp()
        {
            _tracker = new WordAttemptTracker(new SignInputTuning(), Verify, "NONE");
            _tracker.SetTargets(new[] { "YES" });
            _frame = 0;
        }

        private static AslWordVerification Verify(string target, AslWordSegment segment) =>
            segment.IsPartial
                ? AslWordVerifier.VerifyEarly(target, segment.Logits, Labels, Calibration, 0.8f)
                : AslWordVerifier.Verify(target, segment.Logits, Labels, Calibration);

        /// <summary>Scored segment with logits in <see cref="Labels"/> order; Top = softmax over all, best first.</summary>
        private static AslWordSegment Seg(int id, bool partial, int frames, params float[] logits)
        {
            double max = logits.Max();
            double sum = logits.Sum(z => Math.Exp(z - max));
            var top = Enumerable.Range(0, logits.Length)
                .Select(i => new AslWordCandidate(Labels[i], (float)(Math.Exp(logits[i] - max) / sum)))
                .OrderByDescending(c => c.Probability).Take(3).ToArray();
            return new AslWordSegment(logits, top, frames, partial, id);
        }

        private static AslPrediction Idle() => Frame(false, true, null);
        private static AslPrediction Active(bool hand = true) => Frame(true, hand, null);
        private static AslPrediction Early(AslWordSegment seg) => Frame(true, true, seg);
        private static AslPrediction Final(AslWordSegment seg) => Frame(false, true, seg);

        private static AslPrediction Frame(bool active, bool hand, AslWordSegment word) =>
            new AslPrediction(AslMode.Words, word?.Best.Label, word?.Best.Probability ?? 0f, hand, active ? 10 : 0,
                Array.Empty<Vector2[]>(), null, 0f, active, word);

        private List<SignAttempt> Push(params AslPrediction[] frames)
        {
            var attempts = new List<SignAttempt>();
            foreach (var frame in frames)
            {
                var attempt = _tracker.Push(frame, _frame++ / 12f);
                if (attempt != null) attempts.Add(attempt);
            }
            return attempts;
        }

        [Test]
        public void EarlyAccept_GivesOk_AndLocksSegment()
        {
            var attempts = Push(Idle(), Active(), Early(Seg(1, true, 12, 5f, 0f, 0f, 0f)));
            Assert.AreEqual(1, attempts.Count);
            Assert.AreEqual(AttemptResult.Ok, attempts[0].Result);
            Assert.AreEqual("YES", attempts[0].Target);
            CollectionAssert.IsEmpty(Push(Final(Seg(1, false, 20, 5f, 0f, 0f, 0f))));
        }

        [Test]
        public void FinalAccept_GivesOk()
        {
            var attempts = Push(Idle(), Active(), Active(), Final(Seg(1, false, 20, 3f, 0f, 0f, 1f)));
            Assert.AreEqual(1, attempts.Count);
            Assert.AreEqual(AttemptResult.Ok, attempts[0].Result);
            Assert.AreEqual(0, attempts[0].ChoiceIndex);
            Assert.AreEqual("YES", attempts[0].Seen);
            Assert.GreaterOrEqual(attempts[0].Score.Score, SignScoreTiers.Pass);
        }

        [Test]
        public void FinalRejected_BestIsOtherWord_Wrong()
        {
            _tracker.SetTargets(new[] { "NO" });
            var attempts = Push(Idle(), Active(), Final(Seg(1, false, 20, 0f, -5f, 3f, 0f)));
            Assert.AreEqual(AttemptResult.Wrong, attempts[0].Result);
            Assert.AreEqual("HELLO", attempts[0].Seen);
            Assert.AreEqual(-1, attempts[0].ChoiceIndex);
            Assert.Less(attempts[0].Score.Score, SignScoreTiers.Pass);
        }

        [Test]
        public void FinalRejected_BestIsNone_Uncertain()
        {
            _tracker.SetTargets(new[] { "NO" });
            var attempts = Push(Idle(), Active(), Final(Seg(1, false, 20, 0f, -5f, 0f, 3f)));
            Assert.AreEqual(AttemptResult.Uncertain, attempts[0].Result);
            Assert.AreEqual("?", attempts[0].Seen);
        }

        [Test]
        public void NoneOnTop_NeverOk()
        {
            // YES has threshold 0 and is in the top 3, so Verify accepts it, but NONE is the best label.
            var attempts = Push(Idle(), Active(), Final(Seg(1, false, 20, 1f, 0f, -1f, 3f)));
            Assert.AreEqual(AttemptResult.Uncertain, attempts[0].Result);
        }

        [Test]
        public void Choices_PicksIndexOfMatchedChoice()
        {
            _tracker.SetTargets(new[] { "NO", "YES" });
            var attempts = Push(Idle(), Active(), Final(Seg(1, false, 20, 3f, 0f, 0f, 1f)));
            Assert.AreEqual(AttemptResult.Ok, attempts[0].Result);
            Assert.AreEqual(1, attempts[0].ChoiceIndex);
            Assert.AreEqual("YES", attempts[0].Target);
        }

        [Test]
        public void Choices_TwoCloseAccepted_Uncertain()
        {
            _tracker.SetTargets(new[] { "YES", "HELLO" });
            var attempts = Push(Idle(), Active(), Final(Seg(1, false, 20, 2f, -5f, 2f, 1f)));
            Assert.AreEqual(AttemptResult.Uncertain, attempts[0].Result);
        }

        [Test]
        public void Leading_FollowsEarlyBestTarget()
        {
            _tracker.SetTargets(new[] { "NO", "YES" });
            Push(Idle(), Active());
            Assert.AreEqual(-1, _tracker.Live.LeadingChoice);
            CollectionAssert.IsEmpty(Push(Early(Seg(1, true, 12, 2f, 0f, 0f, 0f))));
            Assert.AreEqual(1, _tracker.Live.LeadingChoice);
            CollectionAssert.IsEmpty(Push(Early(Seg(1, true, 16, 0f, 2f, 0f, 0f))));
            Assert.AreEqual(0, _tracker.Live.LeadingChoice);
            Push(Final(Seg(1, false, 20, 0f, 0f, 0f, 3f)));
            Assert.AreEqual(-1, _tracker.Live.LeadingChoice);
        }

        [Test]
        public void IgnoresSegmentStartedBeforeReset()
        {
            Push(Idle(), Active(), Active());
            _tracker.Reset();
            CollectionAssert.IsEmpty(Push(Active(), Final(Seg(5, false, 20, 3f, 0f, 0f, 1f))));
            var attempts = Push(Idle(), Active(), Final(Seg(6, false, 20, 3f, 0f, 0f, 1f)));
            Assert.AreEqual(1, attempts.Count);
            Assert.AreEqual(AttemptResult.Ok, attempts[0].Result);
        }

        [Test]
        public void NoIdleSeenYet_IgnoresSegment()
        {
            CollectionAssert.IsEmpty(Push(Active(), Early(Seg(1, true, 12, 5f, 0f, 0f, 0f))));
        }

        [Test]
        public void TwoSegments_TwoAttempts()
        {
            var attempts = Push(Idle(), Active(), Final(Seg(1, false, 20, 3f, 0f, 0f, 1f)),
                Active(), Final(Seg(2, false, 20, 3f, 0f, 0f, 1f)));
            Assert.AreEqual(2, attempts.Count);
            Assert.IsTrue(attempts.TrueForAll(a => a.Result == AttemptResult.Ok));
        }

        [Test]
        public void Stability_IsHandFrameRatio()
        {
            Push(Idle());
            for (int i = 0; i < 10; i++) Push(Active(hand: i < 8));
            var attempts = Push(Final(Seg(1, false, 10, 3f, 0f, 0f, 1f)));
            Assert.AreEqual(0.8f, attempts[0].Score.Stability, 1e-4f);
            Assert.AreEqual(1f, attempts[0].Score.Speed, 1e-4f);
        }

        [Test]
        public void Live_SigningFollowsSegment()
        {
            Push(Idle());
            Assert.IsFalse(_tracker.Live.Signing);
            Push(Active());
            Assert.IsTrue(_tracker.Live.Signing);
            Assert.IsTrue(_tracker.Live.HandPresent);
        }

        [Test]
        public void AlphabetPredictionsIgnored()
        {
            var letter = new AslPrediction(AslMode.Alphabet, "Y", 0.99f, true, 0, Array.Empty<Vector2[]>(), null, 0f);
            CollectionAssert.IsEmpty(Push(letter, letter));
        }
    }
}
