using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class LearnSignGateTests
    {
        private sealed class FakeView : ILearnSignView
        {
            public LearnSignModel Shown;
            public int Refreshes;
            public bool Open;

            public event Action ViewClosed;

            public void Show(LearnSignModel model)
            {
                Shown = model;
                Open = true;
            }

            public void Refresh() => Refreshes++;

            public void Hide()
            {
                if (!Open) return;
                Open = false;
                ViewClosed?.Invoke();
            }

            public void PlayerPressesEscape() => Hide();
        }

        private static readonly SignLessonInfo Hungry = new SignLessonInfo
        {
            Kind = SignKind.Word, Glyph = "HUNGRY", Meaning = "“đói”",
        };

        private InMemorySignBook _book;
        private FakeView _view;
        private List<ToastMessage> _toasts;
        private LearnSignGate _gate;

        [SetUp]
        public void SetUp()
        {
            _book = new InMemorySignBook("T");
            _view = new FakeView();
            _toasts = new List<ToastMessage>();
            _gate = new LearnSignGate(_book, _view, _toasts.Add);
        }

        [Test]
        public void KnownSignGoesStraightThrough()
        {
            bool ready = false;
            _gate.Require(new SignLessonInfo { Glyph = "T" }, "ctx", () => ready = true);
            Assert.IsTrue(ready);
            Assert.IsNull(_view.Shown);
        }

        [Test]
        public void UnknownSignOpensTheLessonFirst()
        {
            bool ready = false;
            _gate.Require(Hungry, "Goblin mang một ký hiệu bạn chưa học.", () => ready = true);
            Assert.IsFalse(ready);
            Assert.IsTrue(_view.Open);
            Assert.AreEqual("HUNGRY", _view.Shown.Lesson.Glyph);
            Assert.AreEqual("Goblin mang một ký hiệu bạn chưa học.", _view.Shown.Context);
        }

        [Test]
        public void ThreeRightAttemptsAddTheSignToastCloseAndContinue()
        {
            bool ready = false;
            _gate.Require(Hungry, "ctx", () => ready = true, () => Assert.Fail("not a cancel"));
            _gate.RecordAttempt(true, 85, "Đúng.");
            _gate.RecordAttempt(false, 41, "Sai.");
            _gate.RecordAttempt(true, 80, "Đúng.");
            Assert.IsFalse(ready);
            Assert.AreEqual(2, _view.Shown.CorrectCount);
            Assert.AreEqual(80, _view.Shown.LastScore);

            _gate.RecordAttempt(true, 90, "Đúng.");
            Assert.IsTrue(ready);
            Assert.IsTrue(_book.Contains("HUNGRY"));
            Assert.IsFalse(_view.Open);
            Assert.IsNull(_gate.Current);
            Assert.AreEqual(1, _toasts.Count);
            Assert.AreEqual("Đã thêm vào Sổ", _toasts[0].Text);
            Assert.AreEqual("HUNGRY", _toasts[0].Glyph);
            Assert.AreEqual("đói", _toasts[0].Meaning);
        }

        [Test]
        public void LeavingTheLessonCancels()
        {
            bool ready = false, cancelled = false;
            _gate.Require(Hungry, "ctx", () => ready = true, () => cancelled = true);
            _gate.RecordAttempt(true, 85, "Đúng.");
            _view.PlayerPressesEscape();
            Assert.IsTrue(cancelled);
            Assert.IsFalse(ready);
            Assert.IsFalse(_book.Contains("HUNGRY"));
            _gate.RecordAttempt(true, 85, "late");
            Assert.IsFalse(ready);
        }

        [Test]
        public void DotsShowRightAttemptsThenTheNextSlot()
        {
            var model = new LearnSignModel { RequiredCorrect = 3, CorrectCount = 2 };
            CollectionAssert.AreEqual(
                new[] { AttemptResult.Ok, AttemptResult.Ok, AttemptResult.Next }, model.Dots());
            model.CorrectCount = 0;
            CollectionAssert.AreEqual(
                new[] { AttemptResult.Next, AttemptResult.Empty, AttemptResult.Empty }, model.Dots());
            Assert.AreEqual(3, model.Remaining);
        }

        [TestCase(41, ThemeToken.HpRed)]
        [TestCase(72, ThemeToken.HintBorder)]
        [TestCase(85, ThemeToken.Good)]
        public void LastScoreColorByBand(int score, ThemeToken token) =>
            Assert.AreEqual(token, LearnSignModel.ScoreColor(score));
    }
}
