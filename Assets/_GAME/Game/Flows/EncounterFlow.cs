using System;
using System.Collections.Generic;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>A fight or a locked chest/door: what it is, and where its signs come from.</summary>
    public sealed class EncounterRequest
    {
        public EncounterKind Kind;
        public string Name;
        public string Sub;
        public Sprite Picture;
        public int Hp = 20;
        /// <summary>Monster: full HP for the bar (0 = <see cref="Hp"/>); Hp is less when a fight goes on.</summary>
        public int HpMax;
        /// <summary>Monster: its blow ended the fight before it was beaten; called with the HP it has left.</summary>
        public Action<int> Interrupted;
        public float AttackSeconds = 12f;
        public int AttackDamage = 10;
        public string Reward;
        /// <summary>The sign of turn <c>n</c> (0-based); a pick with no glyph ends the encounter.</summary>
        public Func<int, SignPick> NextSign;
        /// <summary>Called once: true when won / opened, false when the player left.</summary>
        public Action<bool> Done;
        /// <summary>Chest/door: how many correct signs open it (a rune door asks F then OPEN = 2).</summary>
        public int Locks = 1;
        /// <summary>Lesson text when the first sign is not learned yet; empty = a default by kind.</summary>
        public string TeachContext;
        /// <summary>Monster: the character on the map, for the fight's world presentation (<see cref="CombatStage"/>).</summary>
        public Transform Target;
        /// <summary>Top line of the "next sign" intro; null = <see cref="SignFxTexts.NextSignBanner"/>.</summary>
        public string IntroBanner;
    }

    /// <summary>
    /// The encounter popup: one sign per blow, chosen by the request; a sign not in the book is taught on the spot.
    /// Wrong signs grow the hint; the goblin hits back on a timer while the popup is on top. Time runs at the
    /// popup's slow-motion scale during a fight and is always restored when it closes.
    /// </summary>
    public sealed class EncounterFlow : IDisposable
    {
        private const float CloseDelay = 1.2f;

        private readonly GameContext _ctx;
        private readonly EncounterScreen _screen;
        private readonly LessonFlow _lessons;
        private readonly PracticeFlow _practice;
        private readonly PopupSignLink _link;

        private EncounterRequest _request;
        private EncounterModel _model;
        private int _turn;
        private int _hintLevel;
        private float _attackElapsed;
        private bool _busy;
        private bool _finished;
        /// <summary>Changes on every Run and End, so a delayed turn of an old encounter does nothing.</summary>
        private int _runId;
        /// <summary>Holds the input (and the goblin's timer) while a new sign is introduced.</summary>
        private readonly SignIntroGate _intro = new SignIntroGate();

        public EncounterFlow(GameContext ctx, EncounterScreen screen, LessonFlow lessons, PracticeFlow practice)
        {
            _ctx = ctx;
            _screen = screen;
            _lessons = lessons;
            _practice = practice;
            _link = PopupSignLink.ForScreen(screen, ctx.Input, Targets, OnAttempt, OnLive);
            screen.Closed += _ => OnClosed();
            screen.ReportRequested += () =>
            {
                if (_model?.Sign == null) return;
                _ctx.Log.Report(_model.Sign.Glyph, _model.Recognized);
                Toast.Show("Đã ghi nhận: model nhận sai. Mẫu này được lưu để train lại.");
            };
            screen.VideoRequested += () =>
            {
                if (_model?.Sign != null) _practice.OpenSingle(_model.Sign.Glyph);
            };
        }

        public bool IsRunning => _request != null;

        public void Run(EncounterRequest request)
        {
            _request = request;
            _turn = 0;
            _finished = false;
            _runId++;
            var presenter = Presenter;
            if (presenter == null)
            {
                Begin(request);
                return;
            }
            int run = _runId;
            CombatStage.SetEngaged(request.Target);
            presenter.Engage(request.Target, request.Name, request.Hp, Mathf.Max(request.Hp, request.HpMax), () =>
            {
                if (run == _runId) Begin(request);
            });
        }

        /// <summary>The fight's world presenter, for a monster on the map; null otherwise (popup only).</summary>
        private ISignStrikePresenter Presenter =>
            _request != null && _request.Kind == EncounterKind.Monster && _request.Target != null ? CombatStage.Presenter : null;

        private void Begin(EncounterRequest request)
        {
            var pick = request.NextSign?.Invoke(0) ?? default;
            if (pick.Glyph == null)
            {
                Toast.Show("Pim chưa có ký hiệu nào để dùng ở đây");
                End(false);
                return;
            }
            bool monster = request.Kind == EncounterKind.Monster;
            string what = _ctx.KindOf(pick.Glyph) == SignKind.Letter ? "chữ " + pick.Glyph : pick.Glyph;
            // A sign taught right now was just signed 3 times: no intro after the lesson.
            bool taught = !_ctx.Progress.Contains(pick.Glyph);
            _lessons.Require(pick.Glyph,
                !string.IsNullOrEmpty(request.TeachContext) ? request.TeachContext :
                monster ? $"{request.Name} chặn đường! Học {what} để ra đòn." : $"{request.Name} khoá bằng ký hiệu {pick.Glyph}. Ký đúng 3 lần để học.",
                () => Open(pick, intro: !taught), () => End(false));
        }

        /// <summary>Tab (the hint key, like signing STUCK) and the goblin attack timer; call every frame with unscaled delta time.</summary>
        public void Tick(float unscaledDeltaTime)
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame && _model?.Sign != null && !_busy && LessonFlow.IsTop(_screen))
                ShowNextHint();
            if (_model == null || _model.Kind != EncounterKind.Monster || _busy || _intro.Active || !LessonFlow.IsTop(_screen)) return;
            if (_request.AttackDamage <= 0) return; // a harmless monster: the timer stays full
            _attackElapsed += unscaledDeltaTime;
            if (_attackElapsed >= _request.AttackSeconds)
            {
                _attackElapsed = 0f;
                int before = _ctx.Progress.Hp;
                _ctx.Progress.Hp = Mathf.Max(CombatStage.MinPlayerHp, before - _request.AttackDamage);
                _model.PlayerHp = _ctx.Progress.Hp;
                _ctx.RefreshHud();
                var presenter = Presenter;
                if (presenter != null)
                {
                    // The blow plays in the world, then the fight stops: Pim presses E again to go on (the monster
                    // keeps the HP it has left).
                    _busy = true;
                    int run = _runId;
                    var request = _request;
                    int left = _model.TargetHp;
                    presenter.MonsterStrike(_request.AttackDamage, before, _ctx.Progress.Hp, _ctx.Progress.HpMax, _screen, () =>
                    {
                        if (run != _runId) return;
                        request.Interrupted?.Invoke(left);
                        End(false);
                    });
                    return;
                }
                Toast.Show($"{_request.Name} đánh trúng Pim · −{_request.AttackDamage} HP");
                _screen.Refresh();
            }
            _model.AttackProgress = _attackElapsed / _request.AttackSeconds;
            _model.AttackSecondsLeft = _request.AttackSeconds - _attackElapsed;
            _screen.SetAttackTimer(_model.AttackProgress, _model.AttackSecondsLeft);
        }

        /// <summary>One hint level up without a miss (Tab): the hint panel shows the next level.</summary>
        private void ShowNextHint()
        {
            var hint = SignHints.For(_ctx.Catalog.Find(_model.Sign.Glyph), Mathf.Min(3, _hintLevel + 1));
            if (hint == null) return;
            _hintLevel = hint.Level;
            _model.Hint = hint;
            _screen.Refresh();
            Toast.Show($"Gợi ý {_hintLevel}: {hint.Text}");
        }

        /// <summary>Demo: the monster's attack timer runs out on the next tick.</summary>
        public void DebugTimeOut()
        {
            if (_request != null) _attackElapsed = _request.AttackSeconds;
        }

        public bool TryForce(bool correct)
        {
            if (!LessonFlow.IsTop(_screen) || _model?.Sign == null || _busy || _intro.Active) return false;
            OnAttempt(_ctx.ForcedAttempt(_model.Sign.Glyph, correct));
            return true;
        }

        /// <summary>Demo: a made-up correct attempt with this score (0–100; under 60 is a wrong sign).</summary>
        public bool TryForceScore(int score)
        {
            if (!LessonFlow.IsTop(_screen) || _model?.Sign == null || _busy || _intro.Active) return false;
            var a = _ctx.ForcedAttempt(_model.Sign.Glyph, score >= SignScoreTiers.Pass);
            a.Score = new SignScoreResult { Score = score, Confidence = score / 100f, Stability = score / 100f, Speed = score / 100f };
            OnAttempt(a);
            return true;
        }

        public void Dispose() => _link.Dispose();

        // ---- turns ----

        private void Open(SignPick pick, bool intro)
        {
            if (_request == null) return;
            bool monster = _request.Kind == EncounterKind.Monster;
            _busy = false;
            _attackElapsed = 0f;
            _model = new EncounterModel
            {
                Kind = _request.Kind,
                TargetName = _request.Name,
                TargetSub = _request.Sub,
                TargetHp = monster ? _request.Hp : _request.Locks,
                TargetHpMax = monster ? Mathf.Max(_request.Hp, _request.HpMax) : _request.Locks,
                TargetPicture = _request.Picture,
                Reward = _request.Reward,
                PlayerHp = _ctx.Progress.Hp,
                PlayerHpMax = _ctx.Progress.HpMax,
                AttackSecondsLeft = _request.AttackSeconds,
            };
            SetSign(pick);
            if (monster) Time.timeScale = _model.TimeScale;
            _screen.Show(_model);
            if (intro) Introduce(pick.Glyph);
            _link.Sync();
        }

        /// <summary>Shows the sign big before it counts: input and the goblin's timer wait until the intro ends.</summary>
        private void Introduce(string glyph)
        {
            // The timer restarts with the new sign: show it full now, not the last turn's fill until the intro ends.
            if (_model != null && _request != null && _model.Kind == EncounterKind.Monster)
            {
                _model.AttackProgress = 0f;
                _model.AttackSecondsLeft = _request.AttackSeconds;
                _screen.SetAttackTimer(0f, _request.AttackSeconds);
            }
            int token = _intro.Begin();
            _link.Sync();
            SignFx.NewSign(glyph, _model?.Sign?.Meaning, _screen, () =>
            {
                if (_intro.End(token)) _link.Sync();
            }, _request?.IntroBanner);
        }

        private void SetSign(SignPick pick)
        {
            _hintLevel = 1;
            _model.Sign = new SignCardInfo
            {
                Kind = _ctx.KindOf(pick.Glyph), Glyph = pick.Glyph, Meaning = _ctx.Catalog.Find(pick.Glyph)?.Meaning ?? pick.Glyph,
                Reason = pick.Reason,
            };
            _model.Hint = SignHints.For(_ctx.Catalog.Find(pick.Glyph), _hintLevel);
            _model.Confusion = ConfusionText(pick.Glyph);
            _model.Score = null;
            _model.Recognized = "";
            _model.Recognizing = false;
        }

        private string ConfusionText(string glyph)
        {
            var top = _ctx.Progress.Get(glyph)?.TopConfusion ?? default;
            var confusable = _ctx.Catalog.Find(glyph)?.FirstConfusable;
            string seen = top.Value > 0 ? $"Pim từng ký nhầm sang {top.Key} ({top.Value} lần). " : "";
            string rule = string.IsNullOrEmpty(confusable?.Glyph) ? "" : $"Với {confusable.Glyph}, {confusable.Note}";
            return (seen + rule).Trim();
        }

        private (SignKind kind, IReadOnlyList<string> targets) Targets() =>
            _model?.Sign == null || _busy || _intro.Active
                ? (SignKind.Word, Array.Empty<string>())
                : (_model.Sign.Kind, new[] { _model.Sign.Glyph });

        private void OnAttempt(SignAttempt a)
        {
            if (_model?.Sign == null || _busy || _intro.Active) return;
            string glyph = _model.Sign.Glyph;
            _ctx.Progress.Record(glyph, a);
            SignInputApply.Encounter(_model, a);
            bool monster = _model.Kind == EncounterKind.Monster;
            if (!EncounterRules.IsHit(a))
            {
                var fx = SignFxResult.From(a);
                if (a.Result == AttemptResult.Wrong)
                {
                    _hintLevel = EncounterRules.NextHintLevel(_hintLevel, a.Result);
                    _model.Hint = SignHints.For(_ctx.Catalog.Find(glyph), _hintLevel);
                    _model.Confusion = ConfusionText(glyph);
                    var fightShow = monster ? Presenter : null;
                    if (fightShow != null)
                    {
                        // The fight's own "MISS!" is the stamp: add only the emoji and what the model saw.
                        fightShow.Fizzle(_screen);
                        fx.Quiet = true;
                    }
                }
                SignFx.Result(fx, _screen);
                _screen.Refresh();
                return;
            }
            // A chest / door: the stamp tells it opened; a goblin blow has its world show instead.
            if (!monster) SignFx.Result(SignFxResult.From(a), _screen);

            _busy = true;
            _link.Sync();
            int score = a.Score?.Score ?? 0;
            int damage = monster ? EncounterRules.Damage(score) : 1;
            int hpBefore = _model.TargetHp;
            _model.TargetHp = Mathf.Max(0, _model.TargetHp - damage);
            var presenter = Presenter;
            if (monster && presenter == null) Toast.Show($"{EncounterFormat.ScoreLabel(EncounterKind.Monster, score)}! {_request.Name} −{damage} HP");
            _screen.Refresh();
            int run = _runId;
            bool won = _model.TargetHp <= 0;

            void Continue()
            {
                if (run != _runId) return; // left, won by Esc, or another encounter started meanwhile
                if (won) End(true);
                else NextTurn();
            }

            if (presenter != null)
            {
                presenter.Strike(new StrikeInfo
                {
                    Tier = StrikeInfo.TierOf(score), Score = score, Damage = damage, HpBefore = hpBefore, HpAfter = _model.TargetHp,
                    HpMax = _model.TargetHpMax, Glyph = glyph, ResumeTimeScale = _model.TimeScale,
                }, _screen, Continue);
                return;
            }
            _ctx.After(CloseDelay, Continue);
        }

        private void NextTurn()
        {
            if (_request == null || !_screen.IsOpen) return;
            _turn++;
            var pick = _request.NextSign?.Invoke(_turn) ?? default;
            if (pick.Glyph == null) pick = new SignPick(_model.Sign.Glyph, SignQueue.ReviewReason);

            void Apply(SignPick p)
            {
                if (_model == null) return;
                SetSign(p);
                _attackElapsed = 0f;
                _busy = false;
                _screen.Refresh();
                _link.Sync();
            }

            if (_ctx.Progress.Contains(pick.Glyph))
            {
                bool changed = pick.Glyph != _model.Sign.Glyph;
                Apply(pick);
                if (changed) Introduce(pick.Glyph);
                return;
            }
            string what = _ctx.KindOf(pick.Glyph) == SignKind.Letter ? "chữ " + pick.Glyph : pick.Glyph;
            string previous = _model.Sign.Glyph;
            _lessons.Require(pick.Glyph, $"Đòn tiếp theo cần {what}, Pim chưa học. Học ngay tại trận!",
                () => Apply(pick), () => Apply(new SignPick(previous, SignQueue.ReviewReason)));
        }

        private void End(bool won)
        {
            if (_finished) return;
            _finished = true;
            _runId++;
            var request = _request;
            var presenter = Presenter;
            _request = null;
            _model = null;
            _busy = false;
            _intro.Cancel();
            SignFx.Clear();
            Time.timeScale = 1f;
            if (presenter != null)
            {
                CombatStage.SetEngaged(null);
                presenter.Disengage(won);
            }
            if (_screen.IsOpen) _screen.Hide();
            request?.Done?.Invoke(won);
        }

        private void OnClosed()
        {
            Time.timeScale = 1f;
            _intro.Cancel();
            if (_request == null || _finished) return;
            // Esc during the pause after the last blow: the target is already beaten, so it still counts.
            if (_busy && _model != null && _model.TargetHp <= 0)
            {
                End(true);
                return;
            }
            Toast.Show("Đã rời " + (_request.Kind == EncounterKind.Monster ? "trận" : _request.Name));
            End(false);
        }

        private void OnLive(SignLive live)
        {
            if (_model == null) return;
            bool recognizing = _model.Recognizing;
            string seen = _model.Recognized;
            int fps = _model.CameraFps;
            SignInputApply.EncounterLive(_model, live);
            if (recognizing != _model.Recognizing || seen != _model.Recognized || fps != _model.CameraFps) _screen.Refresh();
        }
    }
}
