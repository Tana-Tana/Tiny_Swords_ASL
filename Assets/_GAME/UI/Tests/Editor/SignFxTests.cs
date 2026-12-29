using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SignQuest.Audio;

namespace SignQuest.UI.Tests
{
    public sealed class SignFxTests
    {
        private static SignFxResult Ok(int score) => new SignFxResult { Result = AttemptResult.Ok, Score = score };

        private sealed class FakePlayer : ISignFxPlayer
        {
            public readonly List<string> Stamps = new List<string>();
            public string LastBanner;
            public void Result(SignFxLook look, UIScreen screen) => Stamps.Add(look.Stamp);
            public void NewSign(string glyph, string meaning, string banner, UIScreen screen, Action done)
            {
                LastBanner = banner;
                done?.Invoke();
            }
            public void Combo(ComboStep step, UIScreen screen) { }
            public void Clear() { }
        }

        [TearDown]
        public void ResetPlayer()
        {
            SignFx.Player = null;
            SignFx.Texts = new SignFxTexts();
        }

        [Test]
        public void Style_Perfect()
        {
            var l = SignFxStyle.For(Ok(95));
            Assert.AreEqual("HOÀN HẢO!", l.Stamp);
            Assert.AreEqual("95 điểm", l.Line);
            CollectionAssert.AreEqual(new[] { SignFxEmoji.Starstruck }, l.Emojis);
            Assert.AreEqual(SignFxTone.Ok, l.Tone);
            Assert.AreEqual(2, l.FlashPulses);
            Assert.GreaterOrEqual(l.Stars, 6);
        }

        [Test]
        public void Style_Strong()
        {
            var l = SignFxStyle.For(Ok(80));
            Assert.AreEqual("TUYỆT!", l.Stamp);
            CollectionAssert.AreEqual(new[] { SignFxEmoji.Cool }, l.Emojis);
            Assert.AreEqual(1, l.FlashPulses);
        }

        [Test]
        public void Style_Pass()
        {
            var l = SignFxStyle.For(Ok(60));
            Assert.AreEqual("ĐÚNG RỒI!", l.Stamp);
            CollectionAssert.AreEquivalent(new[] { SignFxEmoji.Happy, SignFxEmoji.BigSmile }, l.Emojis);
            Assert.AreEqual(3, l.Stars);
        }

        [Test]
        public void Style_Wrong_ShowsSeen()
        {
            var l = SignFxStyle.For(new SignFxResult { Result = AttemptResult.Wrong, Seen = "C" });
            Assert.AreEqual("CHƯA ĐÚNG", l.Stamp);
            Assert.AreEqual("Máy thấy: <b>C</b>", l.Line);
            Assert.AreEqual(SignFxTone.Wrong, l.Tone);
            Assert.AreEqual(0, l.Stars);
        }

        [Test]
        public void Style_Wrong_NoSeen_NoLine()
        {
            Assert.IsTrue(string.IsNullOrEmpty(SignFxStyle.For(new SignFxResult { Result = AttemptResult.Wrong, Seen = "?" }).Line));
        }

        [Test]
        public void Style_Unsure()
        {
            var l = SignFxStyle.For(new SignFxResult { Result = AttemptResult.Uncertain });
            Assert.AreEqual("?", l.Stamp);
            Assert.AreEqual("Giữ tay rõ trong khung", l.Line);
            CollectionAssert.AreEqual(new[] { SignFxEmoji.Expressionless }, l.Emojis);
            Assert.AreEqual(SignFxTone.Unsure, l.Tone);
        }

        [Test]
        public void Style_Ok_Tier_FollowsScore()
        {
            Assert.AreEqual(2, SignFxStyle.For(Ok(95)).Tier);
            Assert.AreEqual(1, SignFxStyle.For(Ok(80)).Tier);
            Assert.AreEqual(0, SignFxStyle.For(Ok(60)).Tier);
            Assert.AreEqual(2, SignFxStyle.For(new SignFxResult { Result = AttemptResult.Ok, Score = 60, Learned = true }).Tier);
        }

        [Test]
        public void Style_Sub_AppendsToLine()
        {
            StringAssert.EndsWith("· 2/3", SignFxStyle.For(new SignFxResult { Result = AttemptResult.Ok, Score = 70, Sub = "2/3" }).Line);
        }

        [Test]
        public void Style_Learned()
        {
            var l = SignFxStyle.For(new SignFxResult { Result = AttemptResult.Ok, Score = 70, Learned = true });
            Assert.AreEqual("ĐÃ THUỘC!", l.Stamp);
            CollectionAssert.AreEqual(new[] { SignFxEmoji.Starstruck }, l.Emojis);
        }

        [Test]
        public void Style_Quiet_NoStamp()
        {
            var l = SignFxStyle.For(new SignFxResult { Result = AttemptResult.Wrong, Seen = "C", Quiet = true });
            Assert.IsNull(l.Stamp);
            Assert.AreEqual("Máy thấy: <b>C</b>", l.Line);
        }

        [Test]
        public void Combo_CountsResetsAndKeepsOnUnsure()
        {
            var c = new ComboTracker();
            c.Record(AttemptResult.Ok);
            var s = c.Record(AttemptResult.Ok);
            Assert.AreEqual(2, s.Streak);
            Assert.IsTrue(s.ShowCounter);
            Assert.AreEqual(2, c.Record(AttemptResult.Uncertain).Streak);
            Assert.AreEqual(0, c.Record(AttemptResult.Wrong).Streak);
        }

        [Test]
        public void Combo_Milestones()
        {
            var c = new ComboTracker();
            var steps = new List<ComboStep>();
            for (int i = 0; i < 15; i++) steps.Add(c.Record(AttemptResult.Ok));
            Assert.AreEqual(new[] { 3, 5, 10, 15 }, steps.Where(s => s.Milestone).Select(s => s.Streak).ToArray());
            Assert.AreEqual(1, steps[2].Level);
            Assert.AreEqual(SignFxEmoji.ThumbsUp, steps[2].Emoji);
            Assert.AreEqual(2, steps[4].Level);
            Assert.AreEqual(SignFxEmoji.Heart, steps[4].Emoji);
            Assert.AreEqual(3, steps[9].Level);
            Assert.AreEqual(SignFxEmoji.Starstruck, steps[9].Emoji);
            Assert.AreEqual(3, steps[14].Level);
            Assert.AreEqual(0, steps[3].Level);
            var t = new SignFxTexts();
            Assert.AreEqual("Tốt lắm!", t.ComboPraise(1));
            Assert.AreEqual("Xuất sắc!", t.ComboPraise(2));
            Assert.AreEqual("Đỉnh cao!", t.ComboPraise(3));
            Assert.IsFalse(steps[0].ShowCounter);
        }

        [Test]
        public void Combo_WrongAfterStreak_NotifiesToHideCounter()
        {
            var c = new ComboTracker();
            for (int i = 0; i < 4; i++) c.Record(AttemptResult.Ok);
            var s = c.Record(AttemptResult.Wrong);
            Assert.IsTrue(s.Notify);
            Assert.IsFalse(s.ShowCounter);
        }

        [Test]
        public void Combo_Uncertain_DoesNotNotify()
        {
            var c = new ComboTracker();
            c.Record(AttemptResult.Ok);
            c.Record(AttemptResult.Ok);
            Assert.IsFalse(c.Record(AttemptResult.Uncertain).Notify);
            Assert.IsTrue(c.Record(AttemptResult.Ok).Notify);
        }

        [Test]
        public void Style_Quiet_NoFrameFlash()
        {
            Assert.AreEqual(0, SignFxStyle.For(new SignFxResult { Result = AttemptResult.Wrong, Seen = "C", Quiet = true }).FlashPulses);
        }

        [Test]
        public void Combo_Reset()
        {
            var c = new ComboTracker();
            c.Record(AttemptResult.Ok);
            c.Reset();
            Assert.AreEqual(0, c.Streak);
        }

        [Test]
        public void SignIntroGate_BeginEnd()
        {
            var g = new SignIntroGate();
            int t = g.Begin();
            Assert.IsTrue(g.Active);
            Assert.IsTrue(g.End(t));
            Assert.IsFalse(g.Active);
        }

        [Test]
        public void SignIntroGate_EndAfterRunChanged_DoesNotRelease()
        {
            var g = new SignIntroGate();
            int old = g.Begin();
            g.Cancel();
            int now = g.Begin();
            Assert.IsFalse(g.End(old));
            Assert.IsTrue(g.Active);
            Assert.IsTrue(g.End(now));
        }

        [Test]
        public void NewSign_NoPlayer_CallsDoneOnce()
        {
            SignFx.Player = null;
            int n = 0;
            SignFx.NewSign("O", "chữ O", null, () => n++);
            Assert.AreEqual(1, n);
        }

        [Test]
        public void Result_Twice_PlayerSeesTwoCallsInOrder()
        {
            var p = new FakePlayer();
            SignFx.Player = p;
            SignFx.Result(Ok(95), null);
            SignFx.Result(new SignFxResult { Result = AttemptResult.Wrong, Seen = "C" }, null);
            CollectionAssert.AreEqual(new[] { "HOÀN HẢO!", "CHƯA ĐÚNG" }, p.Stamps);
        }

        [Test]
        public void NewSign_DefaultBanner_FromTexts()
        {
            var p = new FakePlayer();
            SignFx.Player = p;
            SignFx.Texts = new SignFxTexts { NextSignBanner = "TIẾP NÀO" };
            SignFx.NewSign("O", "chữ O", null, () => { });
            Assert.AreEqual("TIẾP NÀO", p.LastBanner);
            SignFx.NewSign("O", "chữ O", null, () => { }, "RIÊNG");
            Assert.AreEqual("RIÊNG", p.LastBanner);
        }

        [Test]
        public void Texts_DefaultsMatchDesign()
        {
            var t = new SignFxTexts();
            Assert.AreEqual("KÝ HIỆU TIẾP THEO", t.NextSignBanner);
            Assert.AreEqual("NHẬN QUÀ XONG · CẢM ƠN NÀO", t.ThanksBanner);
            Assert.AreEqual("Combo x4", t.Counter(4));
        }

        [Test]
        public void Style_UsesCustomTexts()
        {
            var t = new SignFxTexts { Perfect = new[] { "QUÁ ĐỈNH!" }, ScoreLine = "{0} pts", SeenLine = "Thấy {0}" };
            var ok = SignFxStyle.For(Ok(95), t);
            Assert.AreEqual("QUÁ ĐỈNH!", ok.Stamp);
            Assert.AreEqual("95 pts", ok.Line);
            Assert.AreEqual("Thấy C", SignFxStyle.For(new SignFxResult { Result = AttemptResult.Wrong, Seen = "C" }, t).Line);
        }

        [Test]
        public void Style_PicksOneOfSeveral()
        {
            var t = new SignFxTexts { Pass = new[] { "A!", "B!", "C!" } };
            for (int i = 0; i < 20; i++) CollectionAssert.Contains(t.Pass, SignFxStyle.For(Ok(65), t).Stamp);
        }

        [Test]
        public void Style_EmptyOrBlankList_FallsBackToDefault()
        {
            var t = new SignFxTexts { Wrong = new string[0], Strong = new[] { " ", null } };
            Assert.AreEqual("CHƯA ĐÚNG", SignFxStyle.For(new SignFxResult { Result = AttemptResult.Wrong }, t).Stamp);
            Assert.AreEqual("TUYỆT!", SignFxStyle.For(Ok(80), t).Stamp);
            Assert.AreEqual("Xuất sắc!", new SignFxTexts { Combo5 = null }.ComboPraise(2));
        }

        [Test]
        public void Style_BrokenFormat_UsesDefaultFormat()
        {
            var t = new SignFxTexts { ScoreLine = "{0 điểm", ComboCounter = "x{1}" };
            Assert.AreEqual("95 điểm", SignFxStyle.For(Ok(95), t).Line);
            Assert.AreEqual("Combo x2", t.Counter(2));
        }

        [Test]
        public void From_Attempt()
        {
            var r = SignFxResult.From(new SignAttempt { Result = AttemptResult.Wrong, Seen = "C", Score = new SignScoreResult { Score = 42 } });
            Assert.AreEqual(AttemptResult.Wrong, r.Result);
            Assert.AreEqual("C", r.Seen);
            Assert.AreEqual(42, r.Score);
        }

        [Test]
        public void SoundKeys_HasSignNextAndCombo()
        {
            Assert.IsNotNull(SoundKeys.Find("sign.next"));
            Assert.IsNotNull(SoundKeys.Find("sign.combo"));
        }
    }
}
