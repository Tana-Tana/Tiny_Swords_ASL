using System;
using System.Collections.Generic;
using SignQuest.UI;
using UnityEngine.InputSystem;

namespace SignQuest.Game
{
    /// <summary>
    /// Runs a conversation in the dialogue popup. A line whose first card is not in the book teaches it first; a card
    /// that is picked plays its event and reward and follows to the next line. Wrong signs grow a hint (1 handshape,
    /// 2 where and how + V for the video at 0.5×, 3 what it is confused with).
    /// </summary>
    public sealed class DialogueFlow : IDisposable
    {
        private readonly GameContext _ctx;
        private readonly DialogueScreen _screen;
        private readonly LessonFlow _lessons;
        private readonly PracticeFlow _practice;
        private readonly PopupSignLink _link;

        private DialogueRunner _runner;
        private DialogueModel _model;
        private int[] _map = new int[0];
        private Action<bool> _onDone;
        private int _hintLevel;
        private string _hintGlyph;

        public DialogueFlow(GameContext ctx, DialogueScreen screen, LessonFlow lessons, PracticeFlow practice)
        {
            _ctx = ctx;
            _screen = screen;
            _lessons = lessons;
            _practice = practice;
            _link = PopupSignLink.ForScreen(screen, ctx.Input, Targets, OnAttempt, OnLive);
            screen.ChoicePicked += OnPicked;
            screen.Closed += _ => OnClosed();
        }

        public bool IsRunning => _runner != null;

        /// <summary>Plays <paramref name="data"/>; <paramref name="onDone"/> gets true when it ran to its end.</summary>
        public void Run(DialogueData data, bool firstMeet, Action<bool> onDone)
        {
            if (data == null || data.Lines.Count == 0)
            {
                onDone?.Invoke(true);
                return;
            }
            _runner = new DialogueRunner(data, _ctx.Catalog, _ctx.Progress, firstMeet);
            _onDone = onDone;
            ShowLine();
        }

        /// <summary>V while a level-2 hint is up: the sample video at half speed.</summary>
        public void Tick()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !LessonFlow.IsTop(_screen) || _hintLevel < HintInfo.VideoLevel) return;
            if (keyboard.vKey.wasPressedThisFrame && _ctx.Progress.Contains(_hintGlyph))
                _practice.OpenSingle(_hintGlyph, halfSpeed: true);
        }

        public bool TryForce(bool correct)
        {
            if (!LessonFlow.IsTop(_screen) || _model == null) return false;
            var (targets, _) = SignInputApply.Choices(_model.Choices);
            if (targets.Count == 0) return false;
            OnAttempt(_ctx.ForcedAttempt(targets[0], correct));
            return true;
        }

        public void Dispose() => _link.Dispose();

        private void ShowLine()
        {
            _hintLevel = 0;
            _hintGlyph = null;
            _model = _runner.BuildModel();
            if (_model.Choices.Count == 0)
            {
                UnityEngine.Debug.LogWarning($"[Game] {_runner.Data.NpcName}: no usable answer on line {_runner.LineIndex}; skipped");
                if (_runner.SkipUnanswerable()) ShowLine();
                else Finish(true);
                return;
            }
            var first = _model.Choices.Count > 0 ? _model.Choices[0] : null;
            if (first != null && !first.Learned)
            {
                // Teach the line's first answer before asking it (Bà Vú: HELLO, then YES).
                _lessons.Require(first.Glyph, TeachContext(first.Glyph), ShowLine, () => Finish(false));
                return;
            }
            _screen.Show(_model);
            _link.Sync();
        }

        private string TeachContext(string glyph)
        {
            string context = _runner.Line?.TeachContext;
            return string.IsNullOrEmpty(context) ? $"Học {glyph} để trả lời {_runner.Data.NpcName}." : context;
        }

        private (SignKind kind, IReadOnlyList<string> targets) Targets()
        {
            if (_model == null) return (SignKind.Word, Array.Empty<string>());
            var (targets, map) = SignInputApply.Choices(_model.Choices);
            _map = map;
            var kind = targets.Count > 0 ? _ctx.KindOf(targets[0]) : SignKind.Word;
            return (kind, targets);
        }

        private void OnAttempt(SignAttempt a)
        {
            if (_model == null) return;
            if (!string.IsNullOrEmpty(a.Target)) _ctx.Progress.Record(a.Target, a);
            int index = SignInputApply.ChoiceIndex(a, _map);
            if (index >= 0)
            {
                _screen.Pick(index);
                return;
            }
            string feedback = SignFeedback.For(a);
            if (a.Result == AttemptResult.Wrong)
            {
                _hintLevel = EncounterRules.NextHintLevel(_hintLevel, a.Result);
                _hintGlyph = !string.IsNullOrEmpty(a.Target) ? a.Target : _model.Choices[0].Glyph;
                var hint = SignHints.For(_ctx.Catalog.Find(_hintGlyph), _hintLevel);
                if (hint != null)
                {
                    feedback += $" · Gợi ý {_hintLevel}: {hint.Text}";
                    if (_hintLevel >= HintInfo.VideoLevel) feedback += " · V: xem video chậm";
                }
            }
            Toast.Show(feedback);
        }

        private void OnPicked(int index)
        {
            var choice = _runner?.ChoiceAt(index);
            string glyph = _runner?.ResolvedSign(choice);
            if (glyph == null) return;
            if (!_ctx.Progress.Contains(glyph))
            {
                _lessons.Require(glyph, TeachContext(glyph), ShowLine);
                return;
            }
            _ctx.Events.Raise(choice.RaiseEvent);
            if (choice.RewardExp > 0 || choice.RewardCoins > 0) _ctx.Reward(choice.RewardExp, choice.RewardCoins, choice.RewardToast);
            else if (!string.IsNullOrEmpty(choice.RewardToast)) Toast.Show(choice.RewardToast);

            if (_runner.Advance(choice)) ShowLine();
            else Finish(true);
        }

        private void Finish(bool completed)
        {
            var done = _onDone;
            _onDone = null;
            _runner = null;
            _model = null;
            if (_screen.IsOpen) _screen.Hide();
            done?.Invoke(completed);
        }

        private void OnClosed()
        {
            // Esc closes the popup: the conversation ends unfinished. A lesson opening on top does not close it.
            if (_runner != null && !_screen.IsOpen) Finish(false);
        }

        private void OnLive(SignLive live)
        {
            if (_model == null) return;
            bool changed = SignInputApply.Highlight(ref _model.Highlighted, -1, live, _map);
            bool recognizing = live.HandPresent || live.Signing;
            if (recognizing != _model.Recognizing)
            {
                _model.Recognizing = recognizing;
                changed = true;
            }
            if (changed) _screen.Refresh();
        }
    }
}
