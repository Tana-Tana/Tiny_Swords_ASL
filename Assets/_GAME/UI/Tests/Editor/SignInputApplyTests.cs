using System;
using System.Collections.Generic;
using AslRecognition;
using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class SignInputApplyTests
    {
        private sealed class FakeLessonView : ILearnSignView
        {
            public bool Open;
            public void Show(LearnSignModel model) => Open = true;
            public void Refresh() { }

            public void Hide()
            {
                Open = false;
                ViewClosed?.Invoke();
            }

            public event Action ViewClosed;
        }

        private static SignAttempt Attempt(AttemptResult result, int score, string seen = "B", int choice = -1,
            AslMode mode = AslMode.Alphabet) =>
            new SignAttempt
            {
                Result = result, Mode = mode, Target = "B", ChoiceIndex = choice, Seen = seen,
                Score = new SignScoreResult { Score = score },
            };

        [Test]
        public void LearnSign_ThreeOkLearns()
        {
            var book = new InMemorySignBook();
            var view = new FakeLessonView();
            var gate = new LearnSignGate(book, view, _ => { });
            bool ready = false;
            gate.Require(new SignLessonInfo { Kind = SignKind.Letter, Glyph = "B" }, "", () => ready = true);

            SignInputApply.LearnSign(gate, Attempt(AttemptResult.Ok, 82, choice: 0));
            SignInputApply.LearnSign(gate, Attempt(AttemptResult.Wrong, 0, "S"));
            Assert.AreEqual(1, gate.Current.CorrectCount);
            Assert.AreEqual(0, gate.Current.LastScore);
            StringAssert.Contains("Model thấy <b>S</b>", gate.Current.Feedback);

            SignInputApply.LearnSign(gate, Attempt(AttemptResult.Ok, 90, choice: 0));
            SignInputApply.LearnSign(gate, Attempt(AttemptResult.Ok, 95, choice: 0));
            Assert.IsTrue(book.Contains("B"));
            Assert.IsTrue(ready);
            Assert.IsFalse(view.Open);
        }

        [Test]
        public void Practice_RecordsSeenAndFeedback()
        {
            var model = new PracticeModel { Source = PracticeSource.SignBook };
            SignInputApply.Practice(model, Attempt(AttemptResult.Wrong, 0, "S"));
            Assert.AreEqual("S", model.LastGlyph);
            Assert.IsFalse(model.LastCorrect);
            CollectionAssert.AreEqual(new[] { AttemptResult.Wrong }, model.Recent);
            StringAssert.Contains("Chưa đúng", model.Feedback);
        }

        [Test]
        public void PracticeLive_LeavesSecondGlyph()
        {
            var model = new PracticeModel { SecondGlyph = "S", SecondProbability = 0.08f };
            SignInputApply.PracticeLive(model, new SignLive { Seen = "B", HoldSeconds = 0.28f, HoldRequired = 0.4f, Fps = 12 });
            Assert.AreEqual("B", model.TopGlyph);
            Assert.AreEqual(0.28f, model.HoldSeconds, 1e-5f);
            Assert.AreEqual(12, model.CameraFps);
            Assert.AreEqual("S", model.SecondGlyph);
        }

        [Test]
        public void PracticeLive_WordsKeepHoldRequired()
        {
            var model = new PracticeModel();
            SignInputApply.PracticeLive(model, new SignLive { Seen = "HELLO", HoldRequired = 0f });
            Assert.AreEqual(0.4f, model.HoldRequired, 1e-5f);
            Assert.AreEqual(0f, model.HoldSeconds);
        }

        [Test]
        public void Encounter_ScoreAndLive()
        {
            var model = new EncounterModel();
            var attempt = Attempt(AttemptResult.Ok, 92, choice: 0);
            SignInputApply.Encounter(model, attempt);
            Assert.AreSame(attempt.Score, model.Score);

            SignInputApply.EncounterLive(model, new SignLive { Signing = true, Seen = "Y", Fps = 13 });
            Assert.IsTrue(model.Recognizing);
            Assert.AreEqual("Y", model.Recognized);
            Assert.AreEqual(13, model.CameraFps);
            SignInputApply.EncounterLive(model, new SignLive());
            Assert.IsFalse(model.Recognizing);
        }

        [Test]
        public void Choices_SkipUnlearned_MapBack()
        {
            var choices = new List<SignChoiceInfo>
            {
                new SignChoiceInfo { Glyph = "YES" },
                new SignChoiceInfo { Glyph = "HELP", Learned = false },
                new SignChoiceInfo { Glyph = "NO" },
            };
            var (targets, map) = SignInputApply.Choices(choices);
            CollectionAssert.AreEqual(new[] { "YES", "NO" }, targets);
            CollectionAssert.AreEqual(new[] { 0, 2 }, map);
            Assert.AreEqual(2, SignInputApply.ChoiceIndex(Attempt(AttemptResult.Ok, 80, "NO", 1, AslMode.Words), map));
        }

        [Test]
        public void ChoiceIndex_WrongIsMinusOne()
        {
            Assert.AreEqual(-1, SignInputApply.ChoiceIndex(Attempt(AttemptResult.Wrong, 0), new[] { 0, 1 }));
            Assert.AreEqual(-1, SignInputApply.ChoiceIndex(Attempt(AttemptResult.Ok, 80, choice: 5), new[] { 0, 1 }));
        }

        [Test]
        public void Highlight_ChangesOnlyOnDifference()
        {
            int highlighted = -1;
            var map = new[] { 0, 2 };
            Assert.IsTrue(SignInputApply.Highlight(ref highlighted, -1, new SignLive { LeadingChoice = 1 }, map));
            Assert.AreEqual(2, highlighted);
            Assert.IsFalse(SignInputApply.Highlight(ref highlighted, -1, new SignLive { LeadingChoice = 1 }, map));
            // Nothing leading any more: back to the popup's own highlight.
            Assert.IsTrue(SignInputApply.Highlight(ref highlighted, 0, new SignLive { LeadingChoice = -1 }, map));
            Assert.AreEqual(0, highlighted);
        }
    }

    public sealed class SignFeedbackTests
    {
        private static SignAttempt Attempt(AttemptResult result, int score, string seen, AslMode mode = AslMode.Alphabet) =>
            new SignAttempt { Result = result, Mode = mode, Seen = seen, Score = new SignScoreResult { Score = score } };

        [TestCase(95, "Hoàn hảo.")]
        [TestCase(80, "Rất chắc tay.")]
        [TestCase(62, "Thử giữ yên và rõ hơn để được điểm cao hơn.")]
        public void Feedback_Ok(int score, string tail)
        {
            Assert.AreEqual("<b>Đúng rồi!</b> " + tail, SignFeedback.For(Attempt(AttemptResult.Ok, score, "B")));
        }

        [Test]
        public void Feedback_WrongNamesSeen()
        {
            Assert.AreEqual("<b>Chưa đúng.</b> Model thấy <b>S</b>.", SignFeedback.For(Attempt(AttemptResult.Wrong, 0, "S")));
        }

        [Test]
        public void Feedback_UncertainByMode()
        {
            Assert.AreEqual("Model <b>không chắc</b>. Đưa tay vào giữa khung và giữ yên.",
                SignFeedback.For(Attempt(AttemptResult.Uncertain, 0, "?")));
            Assert.AreEqual("Model <b>không chắc</b>. Giơ tay, ký rõ rồi hạ tay.",
                SignFeedback.For(Attempt(AttemptResult.Uncertain, 0, "?", AslMode.Words)));
        }
    }
}
