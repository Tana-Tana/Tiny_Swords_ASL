using System;
using System.Collections.Generic;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// The practice popup: a station round planned by <see cref="SignQueue.BuildStationPlan"/> (warm-up, weak spots,
    /// quick check without video or hints), or free practice of one sign from the book or a fight.
    /// </summary>
    public sealed class PracticeFlow : IDisposable
    {
        private const float NextTurnDelay = 1.5f;
        private const int StationTurns = 5;

        private readonly GameContext _ctx;
        private readonly PracticeScreen _screen;
        private readonly PopupSignLink _link;

        private PracticeModel _model;
        private List<SignPick> _plan = new List<SignPick>();
        private int _turn;
        private int _sessionCorrect;
        private float _nextTurnAt = -1f;
        private Action _onStationDone;
        private readonly ComboTracker _combo = new ComboTracker();
        /// <summary>Holds the input while the next turn's sign is introduced.</summary>
        private readonly SignIntroGate _intro = new SignIntroGate();

        /// <summary>The popup closed (the book refreshes its cards).</summary>
        public event Action Closed;

        public PracticeFlow(GameContext ctx, PracticeScreen screen)
        {
            _ctx = ctx;
            _screen = screen;
            _link = PopupSignLink.ForScreen(screen, ctx.Input, Targets, OnAttempt, OnLive);
            screen.SkipRequested += () => NextTurn(skip: true);
            screen.BackRequested += () => screen.Hide();
            screen.ReportRequested += () =>
            {
                if (_model?.Sign == null) return;
                _ctx.Log.Report(_model.Sign.Glyph, _model.TopGlyph);
                Toast.Show("Đã ghi nhận: model nhận sai. Mẫu này được lưu để train lại.");
            };
            screen.Closed += _ =>
            {
                _nextTurnAt = -1f;
                _intro.Cancel();
                SignFx.Clear();
                _model = null;
                _onStationDone = null;
                Closed?.Invoke();
            };
        }

        /// <summary>A 5-turn station round; <paramref name="onFinished"/> runs when all turns are done.</summary>
        public void OpenStation(Action onFinished)
        {
            _plan = _ctx.Queue.BuildStationPlan();
            if (_plan.Count == 0)
            {
                Toast.Show("Trạm Luyện Tập: học ít nhất 2 ký hiệu rồi quay lại nhé");
                return;
            }
            _model = new PracticeModel
            {
                Source = PracticeSource.Station,
                ExpToday = 0, ExpCap = 150, CoinToday = 0, CoinCap = 40,
                Phases = new List<PracticePhase>
                {
                    new PracticePhase { Name = "Khởi động", Turns = new List<AttemptResult> { AttemptResult.Next } },
                    new PracticePhase { Name = "Ôn điểm yếu", Turns = new List<AttemptResult> { AttemptResult.Empty, AttemptResult.Empty } },
                    new PracticePhase
                    {
                        Name = "Kiểm tra nhanh", HidesVideo = true,
                        Turns = new List<AttemptResult> { AttemptResult.Empty, AttemptResult.Empty },
                    },
                },
            };
            _turn = 0;
            _sessionCorrect = 0;
            _nextTurnAt = -1f;
            _combo.Reset();
            _intro.Cancel();
            SetSign(_plan[0].Glyph, _plan[0].Reason, hint: true);
            _screen.Show(_model);
            _onStationDone = onFinished;
            _link.Sync();
        }

        /// <summary>Free practice of one learned sign; <paramref name="halfSpeed"/> plays the video at 0.5×.</summary>
        public void OpenSingle(string glyph, bool halfSpeed = false)
        {
            if (!_ctx.Progress.Contains(glyph))
            {
                Toast.Show(glyph + " chưa có trong Sổ");
                return;
            }
            _nextTurnAt = -1f;
            _onStationDone = null;
            _combo.Reset();
            _intro.Cancel();
            _model = new PracticeModel { Source = PracticeSource.SignBook };
            SetSign(glyph, "Luyện tự do · không tính vào lượt trạm", hint: true);
            _screen.Show(_model);
            if (halfSpeed) _screen.SetVideoHalfSpeed(true);
            _link.Sync();
        }

        /// <summary>Moves on after a station turn; call every frame.</summary>
        public void Tick()
        {
            if (_nextTurnAt < 0f || Time.unscaledTime < _nextTurnAt) return;
            _nextTurnAt = -1f;
            NextTurn(skip: false);
        }

        public bool TryForce(bool correct)
        {
            if (!LessonFlow.IsTop(_screen) || _model?.Sign == null || _nextTurnAt >= 0f) return false;
            OnAttempt(_ctx.ForcedAttempt(_model.Sign.Glyph, correct));
            return true;
        }

        public void Dispose() => _link.Dispose();

        private void SetSign(string glyph, string reason, bool hint)
        {
            var s = _ctx.Progress.Get(glyph);
            _model.Sign = _ctx.Lesson(glyph);
            _model.Subtitle = reason;
            _model.Hint = hint ? SignHints.For(_ctx.Catalog.Find(glyph), 1) : null;
            _model.Medal = Mastery.Medal(s);
            _model.LearnedAt = s?.LearnedAt;
            var top = s?.TopConfusion ?? default;
            _model.OftenConfusedAs = top.Key;
            _model.ConfusedCount = top.Value;
            _model.Confusables = new List<string>();
            foreach (var c in _ctx.Catalog.Find(glyph)?.Confusables ?? new List<Confusable>())
                if (!string.IsNullOrEmpty(c.Glyph)) _model.Confusables.Add(c.Glyph);
            var (correctNeeded, accuracyNeeded) = Mastery.NextMedalNeeds(s);
            int accuracy = Mathf.Max(0, s?.Accuracy ?? 0);
            _model.CorrectCount = s?.Correct ?? 0;
            _model.CorrectNeeded = correctNeeded;
            _model.Accuracy = accuracy;
            _model.AccuracyNeeded = accuracyNeeded;
            _model.Mastery = (s?.Correct ?? 0) * accuracy / 100;
            _model.Recent = s != null ? new List<AttemptResult>(s.Recent) : new List<AttemptResult>();
            _model.SeenIn = string.IsNullOrEmpty(s?.LearnedAt) ? new List<string>() : new List<string> { s.LearnedAt };
            _model.TopGlyph = "";
            _model.HoldSeconds = 0f;
            _model.Feedback = "";
        }

        private (SignKind kind, IReadOnlyList<string> targets) Targets() =>
            _model?.Sign == null || _nextTurnAt >= 0f || _intro.Active
                ? (SignKind.Word, Array.Empty<string>())
                : (_model.Sign.Kind, new[] { _model.Sign.Glyph });

        private void OnAttempt(SignAttempt a)
        {
            if (_model?.Sign == null || _nextTurnAt >= 0f || _intro.Active) return;
            string glyph = _model.Sign.Glyph;
            _ctx.Progress.Record(glyph, a);
            SignInputApply.Practice(_model, a);
            _model.Accuracy = Mathf.Max(0, _ctx.Progress.Get(glyph)?.Accuracy ?? 0);
            if (a.Result == AttemptResult.Ok) _sessionCorrect++;
            _screen.Refresh();
            SignFx.Result(SignFxResult.From(a), _screen);
            var combo = _combo.Record(a.Result);
            if (combo.Notify) SignFx.Combo(combo, _screen);
            if (_model.IsSession) _nextTurnAt = Time.unscaledTime + NextTurnDelay;
        }

        private void NextTurn(bool skip)
        {
            // Skip pressed during the automatic pause: cancel the pending move so it does not advance a second turn.
            _nextTurnAt = -1f;
            if (_model == null || !_screen.IsOpen || !_model.IsSession) return;
            if (skip) _model.Skip();
            _turn++;
            if (_turn >= Mathf.Min(StationTurns, _plan.Count))
            {
                int exp = 5 * _sessionCorrect;
                var done = _onStationDone;
                _screen.Hide();
                _ctx.Reward(exp, _sessionCorrect, $"Xong lượt luyện: đúng {_sessionCorrect}/{_plan.Count}");
                _ctx.Events.Raise("station:done");
                done?.Invoke();
                return;
            }
            var pick = _plan[_turn];
            SetSign(pick.Glyph, pick.Reason, hint: _turn < 3);
            _screen.Refresh();
            // The new turn's sign is shown big first; signs made meanwhile are not counted.
            int token = _intro.Begin();
            _link.Sync();
            SignFx.NewSign(pick.Glyph, _model.Sign?.Meaning, _screen, () =>
            {
                if (_intro.End(token)) _link.Sync();
            });
        }

        private void OnLive(SignLive live)
        {
            if (_model == null) return;
            SignInputApply.PracticeLive(_model, live);
            _screen.Refresh();
        }
    }
}
