using System;
using System.Collections.Generic;
using AslRecognition;
using NUnit.Framework;
using UnityEngine;

namespace SignQuest.UI.Tests
{
    public sealed class LetterAttemptTrackerTests
    {
        private const float Step = 1f / 12f; // ~12 results per second, as measured in Play

        private LetterAttemptTracker _tracker;
        private int _frame;

        [SetUp]
        public void SetUp()
        {
            _tracker = new LetterAttemptTracker(new SignInputTuning());
            _tracker.SetTarget("B");
            _frame = 0;
        }

        private static AslPrediction Frame(string label, float confidence = 0.95f, bool hand = true,
            AslMode mode = AslMode.Alphabet) =>
            new AslPrediction(mode, label, confidence, hand, 0,
                hand ? new[] { SignScorerTests.Hand(0.1f) } : Array.Empty<Vector2[]>(), null, 0f);

        /// <summary>Pushes the frames one step apart and returns every finished attempt.</summary>
        private List<SignAttempt> Push(params AslPrediction[] frames)
        {
            var attempts = new List<SignAttempt>();
            foreach (var frame in frames)
            {
                var attempt = _tracker.Push(frame, _frame++ * Step);
                if (attempt != null) attempts.Add(attempt);
            }
            return attempts;
        }

        private static AslPrediction[] Repeat(AslPrediction frame, int count)
        {
            var frames = new AslPrediction[count];
            for (int i = 0; i < count; i++) frames[i] = frame;
            return frames;
        }

        private List<SignAttempt> Push(string label, int count) => Push(Repeat(Frame(label), count));

        [Test]
        public void HoldTargetFourTenths_GivesOk()
        {
            var attempts = Push("B", 6); // 0 … 0.417 s
            Assert.AreEqual(1, attempts.Count);
            Assert.AreEqual(AttemptResult.Ok, attempts[0].Result);
            Assert.AreEqual("B", attempts[0].Seen);
            Assert.AreEqual(0, attempts[0].ChoiceIndex);
            Assert.GreaterOrEqual(attempts[0].Score.Score, SignScoreTiers.Pass);
        }

        [Test]
        public void ShortHold_GivesNothing()
        {
            CollectionAssert.IsEmpty(Push("B", 4));
        }

        [Test]
        public void OneStrayFrame_DoesNotResetHold()
        {
            var attempts = Push(Frame("B"), Frame("B"), Frame("B"), Frame("S"), Frame("B"), Frame("B"), Frame("B"));
            Assert.AreEqual(1, attempts.Count);
            Assert.AreEqual(AttemptResult.Ok, attempts[0].Result);
        }

        [Test]
        public void OtherLetterHeldEightTenths_GivesWrong()
        {
            var attempts = Push("S", 11); // 0 … 0.833 s
            Assert.AreEqual(1, attempts.Count);
            Assert.AreEqual(AttemptResult.Wrong, attempts[0].Result);
            Assert.AreEqual("S", attempts[0].Seen);
            Assert.AreEqual(-1, attempts[0].ChoiceIndex);
            Assert.AreEqual(0, attempts[0].Score.Score);
        }

        [Test]
        public void OtherLetterBriefly_IsNotWrong()
        {
            var attempts = Push("S", 6);
            attempts.AddRange(Push("B", 6));
            Assert.AreEqual(1, attempts.Count);
            Assert.AreEqual(AttemptResult.Ok, attempts[0].Result);
        }

        [Test]
        public void JitteringThreeSeconds_GivesUncertain()
        {
            var labels = new[] { "A", "S", "E" };
            var attempts = new List<SignAttempt>();
            for (int i = 0; i <= 36; i++) attempts.AddRange(Push(Frame(labels[i % 3])));
            Assert.AreEqual(1, attempts.Count);
            Assert.AreEqual(AttemptResult.Uncertain, attempts[0].Result);
            Assert.AreEqual("?", attempts[0].Seen);
        }

        [Test]
        public void HoldingAfterOkDoesNotRepeat()
        {
            var attempts = Push("B", 60); // 5 s
            Assert.AreEqual(1, attempts.Count);
            Assert.AreEqual(AttemptResult.Ok, attempts[0].Result);
        }

        [Test]
        public void NoisyFrameAfterOk_DoesNotRepeat()
        {
            var attempts = Push("B", 6);
            attempts.AddRange(Push(Frame("B", 0.6f))); // one low-confidence frame
            attempts.AddRange(Push("B", 12));
            attempts.AddRange(Push(Frame("S")));       // one stray label
            attempts.AddRange(Push("B", 30));
            Assert.AreEqual(1, attempts.Count);
        }

        [Test]
        public void ChangedShapeThenAgain_GivesSecondOk()
        {
            var attempts = Push("B", 6);
            attempts.AddRange(Push("S", 2));
            attempts.AddRange(Push("B", 6));
            Assert.AreEqual(2, attempts.Count);
            Assert.IsTrue(attempts.TrueForAll(a => a.Result == AttemptResult.Ok));
        }

        [Test]
        public void LowerHandThenAgain_GivesSecondOk()
        {
            var attempts = Push("B", 6);
            attempts.AddRange(Push(Frame("nothing", 1f, hand: false)));
            attempts.AddRange(Push("B", 6));
            Assert.AreEqual(2, attempts.Count);
            Assert.IsTrue(attempts.TrueForAll(a => a.Result == AttemptResult.Ok));
        }

        [Test]
        public void LowConfidenceOrNothing_DoesNotCount()
        {
            var attempts = Push(Repeat(Frame("B", 0.6f), 12));
            attempts.AddRange(Push(Repeat(Frame("nothing", 0.99f), 12)));
            CollectionAssert.IsEmpty(attempts);
        }

        [Test]
        public void ResetClearsHold()
        {
            Push("B", 4);
            _tracker.Reset();
            CollectionAssert.IsEmpty(Push("B", 2));
        }

        [Test]
        public void TargetCaseInsensitive()
        {
            _tracker.SetTarget(" b ");
            var attempts = Push("B", 6);
            Assert.AreEqual(AttemptResult.Ok, attempts[0].Result);
        }

        [Test]
        public void WordsPredictionsIgnored()
        {
            CollectionAssert.IsEmpty(Push(Repeat(Frame("B", 0.95f, true, AslMode.Words), 12)));
        }

        [Test]
        public void Live_ReportsHoldOnlyForTarget()
        {
            Push("B", 3);
            Assert.IsTrue(_tracker.Live.HandPresent);
            Assert.AreEqual("B", _tracker.Live.Seen);
            Assert.AreEqual(2 * Step, _tracker.Live.HoldSeconds, 1e-4f);
            Assert.AreEqual(0.4f, _tracker.Live.HoldRequired, 1e-4f);

            Push("S", 3);
            Assert.AreEqual("S", _tracker.Live.Seen);
            Assert.AreEqual(0f, _tracker.Live.HoldSeconds);

            Push(Frame("nothing", 1f, hand: false));
            Assert.IsFalse(_tracker.Live.HandPresent);
            Assert.AreEqual("", _tracker.Live.Seen);
        }

        [Test]
        public void FastSteadyHold_ScoresPerfect()
        {
            var attempts = Push(Repeat(Frame("B", 1f), 6));
            Assert.AreEqual(100, attempts[0].Score.Score);
        }
    }
}
