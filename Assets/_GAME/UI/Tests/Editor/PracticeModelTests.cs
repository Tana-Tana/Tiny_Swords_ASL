using System.Collections.Generic;
using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class PracticeModelTests
    {
        private static PracticePhase Phase(string name, params AttemptResult[] turns) =>
            new PracticePhase { Name = name, Turns = new List<AttemptResult>(turns) };

        /// <summary>Station.dc.html: 4 turns done, the 5th of 10 is current.</summary>
        private static PracticeModel Round() => new PracticeModel
        {
            Source = PracticeSource.Station,
            Phases = new List<PracticePhase>
            {
                Phase("Khởi động", AttemptResult.Ok, AttemptResult.Ok),
                Phase("Ôn điểm yếu", AttemptResult.Ok, AttemptResult.Wrong, AttemptResult.Next, AttemptResult.Empty),
                Phase("Ôn đến hạn", AttemptResult.Empty, AttemptResult.Empty),
                new PracticePhase
                {
                    Name = "Kiểm tra nhanh", HidesVideo = true,
                    Turns = new List<AttemptResult> { AttemptResult.Empty, AttemptResult.Empty },
                },
            },
        };

        [Test]
        public void CurrentPhaseSaysWhichTurnItIs()
        {
            var round = Round();
            Assert.AreEqual(1, round.CurrentPhase);
            Assert.AreEqual("Ôn điểm yếu · lượt 5/10", round.PhaseLabel(1));
            Assert.AreEqual("Khởi động", round.PhaseLabel(0));
        }

        [Test]
        public void RecordFillsTheTurnAndMovesToTheNext()
        {
            var round = Round();
            round.Record(AttemptResult.Ok, "T", "ok");
            CollectionAssert.AreEqual(
                new[] { AttemptResult.Ok, AttemptResult.Wrong, AttemptResult.Ok, AttemptResult.Next },
                round.Phases[1].Turns);
            round.Record(AttemptResult.Wrong, "S", "no");
            Assert.AreEqual(2, round.CurrentPhase);
            Assert.AreEqual(AttemptResult.Next, round.Phases[2].Turns[0]);
            Assert.AreEqual("S", round.LastGlyph);
            Assert.IsFalse(round.LastCorrect);
        }

        [Test]
        public void QuickCheckHidesTheVideoAndTheRoundEnds()
        {
            var round = Round();
            for (int i = 0; i < 4; i++) round.Record(AttemptResult.Ok, "T", "");
            Assert.AreEqual(3, round.CurrentPhase);
            Assert.IsTrue(round.VideoHidden);
            round.Record(AttemptResult.Ok, "T", "");
            round.Skip();
            Assert.AreEqual(-1, round.CurrentPhase);
            Assert.IsFalse(round.VideoHidden);
            Assert.AreEqual(AttemptResult.Wrong, round.Phases[3].Turns[1], "a skipped turn counts as missed");
        }

        [Test]
        public void SingleSignPracticeHasNoRound()
        {
            var practice = new PracticeModel { Source = PracticeSource.SignBook };
            Assert.AreEqual(-1, practice.CurrentPhase);
            Assert.AreEqual("LUYỆN 1 KÝ HIỆU", practice.Title);
            practice.Record(AttemptResult.Ok, "T", "");
            Assert.AreEqual(1, practice.CorrectCount);
        }

        [Test]
        public void RecentKeepsTheLastTen()
        {
            var practice = new PracticeModel { Source = PracticeSource.SignBook };
            for (int i = 0; i < 10; i++) practice.Record(AttemptResult.Wrong, "S", "");
            practice.Record(AttemptResult.Ok, "T", "");
            Assert.AreEqual(PracticeModel.RecentCount, practice.Recent.Count);
            Assert.AreEqual(AttemptResult.Ok, practice.Recent[9]);
        }

        [Test]
        public void Labels()
        {
            var practice = new PracticeModel
            {
                ExpToday = 90, ExpCap = 150, CoinToday = 24, CoinCap = 40, HoldSeconds = 0.28f, SecondGlyph = "S",
                SecondProbability = 0.08f, OftenConfusedAs = "S", ConfusedCount = 2, Medal = SignMedal.Bronze,
                LearnedAt = "Học Viện Lâu đài",
            };
            Assert.AreEqual("TRẠM LUYỆN TẬP", practice.Title);
            Assert.AreEqual("Hôm nay EXP 90/150 · coin 24/40", practice.DailyLabel);
            Assert.AreEqual("0,28 / 0,4 s", practice.HoldLabel);
            Assert.AreEqual(0.7f, practice.HoldRatio, 1e-4f);
            Assert.AreEqual("top-2: S 0,08", practice.SecondLabel);
            Assert.AreEqual("Hay nhầm thành S (2 lần)", practice.ConfusedLabel);
            Assert.AreEqual("Học ở Học Viện Lâu đài", practice.LearnedAtLabel);
            Assert.AreEqual("TỚI BẠC", practice.NextMedalLabel);
        }

        [Test]
        public void NextMedalStopsAtDiamond()
        {
            Assert.AreEqual(SignMedal.Bronze, PracticeModel.NextMedal(SignMedal.New));
            Assert.AreEqual(SignMedal.Gold, PracticeModel.NextMedal(SignMedal.Silver));
            Assert.AreEqual(SignMedal.Diamond, PracticeModel.NextMedal(SignMedal.Diamond));
            Assert.AreEqual("ĐÃ ĐẠT KIM CƯƠNG", new PracticeModel { Medal = SignMedal.Diamond }.NextMedalLabel);
        }

        [Test]
        public void RatiosAreClamped()
        {
            Assert.AreEqual(7f / 15f, PracticeModel.Ratio(7, 15), 1e-4f);
            Assert.AreEqual(1f, PracticeModel.Ratio(20, 15));
            Assert.AreEqual(1f, PracticeModel.Ratio(3, 0));
        }

        [Test]
        public void TurnColors()
        {
            Assert.AreEqual(ThemeToken.Gold, PracticeModel.TurnColor(AttemptResult.Next));
            Assert.AreEqual(ThemeToken.Slate, PracticeModel.TurnColor(AttemptResult.Empty));
            Assert.AreEqual(ThemeToken.HpRed, PracticeModel.TurnColor(AttemptResult.Wrong));
            Assert.AreEqual(ThemeToken.Unsure, PracticeModel.TurnColor(AttemptResult.Uncertain));
        }
    }
}
